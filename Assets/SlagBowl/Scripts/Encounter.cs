using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    public enum Goal { WipeOut, HoldOut, Demolition, Boss, LastCar, Range, Convoy }

    /// <summary>Runs one fight: objective, gang spawns and the finish.</summary>
    public partial class Encounter : MonoBehaviour
    {
        public Goal goal; public NodeType type; public float timer, budget, startBudget; public readonly List<Destructible> depots = new List<Destructible>(); public Vehicle boss;
        /// <summary>The convoy's hauler; caught: it was wrecked in time. ambush: the gang was waiting for you.</summary>
        [System.NonSerialized] public Vehicle haul; [System.NonSerialized] public bool caught, ambush; bool haulOut, sprung; float track = 7; readonly float[] lone = new float[16];
        GameManager G; RunState run; System.Random rnd; float next, pool; int pending, elites; bool done, bet; int depth;
        public float Cap { get { var T = GameTuning.I; return Mathf.Min(T.aliveMax + (Net.Crowd + 1) / 2, T.aliveBase + depth / 4 + (goal == Goal.HoldOut ? 1 : 0) + (bet ? 1 : 0) + Net.Crowd); } }

        public static Encounter Create(GameManager g, NodeType type)
        {
            var e = new GameObject("Encounter").AddComponent<Encounter>(); e.G = g; e.run = g.run; e.type = type; e.rnd = g.run.Rng(77); e.depth = g.run.Depth; e.bet = g.run.bet; g.run.bet = false; var T = GameTuning.I;
            double x = e.rnd.NextDouble(); TargetRange.Clear(); e.goal = type == NodeType.Range ? Goal.Range : type == NodeType.Boss ? Goal.Boss : type == NodeType.Elite || e.depth == 0 || x < .3 ? Goal.WipeOut : x < .54 ? Goal.LastCar : x < .78 ? Goal.HoldOut : Goal.Demolition; if (type == NodeType.Convoy) e.goal = Goal.Convoy; e.ambush = g.node != null && g.node.ambush; if (e.ambush || Net.Villains && (e.goal == Goal.LastCar || e.goal == Goal.Convoy)) e.goal = Goal.WipeOut; e.budget = (T.budgetBase + T.budgetPerRow * e.depth) * (BadPart.Loud(e.run) ? 1.2f : 1) * (e.bet ? 1.35f : 1) * (1 + .08f * e.run.heat) * Net.Tough(Net.Gang); e.startBudget = e.budget; e.pool = e.budget * T.scrapPerCost * (e.bet ? 2 : 1);
            e.elites = type == NodeType.Elite ? 1 + g.run.act / 2 + Net.Extra : e.bet ? 1 : 0; e.timer = e.goal == Goal.Convoy ? 75 : 45 + g.run.act * 8; if (e.goal == Goal.Demolition) e.PlaceDepots(); if (type == NodeType.Elite) e.budget *= .6f; if (e.goal == Goal.Range) { e.timer = T.rangeTime; TargetRange.Build(g.arena, e.rnd, T.rangeTargets); } return e;
        }
        public static Encounter CreateMatch(GameManager g) { var e = new GameObject("Encounter").AddComponent<Encounter>(); e.G = g; e.run = g.run; e.rnd = new System.Random(g.run.seed); e.goal = Goal.LastCar; e.derbyIn = true; return e; }
        bool derbyIn; string DerbyStatus { get { if (Net.MatchStatus is string say) return say; int n = netLeft >= 0 ? netLeft : G.match ? G.HostilesAlive : G.EnemiesAlive + pending; return n + (n == 1 ? " RIVAL LEFT" : " RIVALS LEFT"); } }
        public string Title { get { return ambush ? "AMBUSH" : goal == Goal.Convoy ? "CONVOY" : Net.MatchTitle ?? (goal == Goal.Range ? "TARGET RANGE" : goal == Goal.LastCar ? (G.match && G.matchTeams ? "LAST TEAM ROLLING" : "LAST CAR ROLLING") : goal == Goal.Boss ? EnemyKind.BossName[run.Boss] : goal == Goal.WipeOut ? (type == NodeType.Elite ? "ELITE HUNT" : "WIPE THEM OUT") : goal == Goal.HoldOut ? "HOLD OUT" : "DEMOLITION"); } }
        public string Brief { get { return Net.MatchBrief != null ? Net.MatchBrief : Net.Foes ? "Wreck " + Net.Hero + " and you are the hero. Drop in as a gang car, or work the dangers from above" : ambush ? "They were waiting for you. Wreck the whole gang" : goal == Goal.Convoy ? "Wreck the hauler before it gets away. It carries a better upgrade" : goal == Goal.Range ? "Smash every target before the clock runs out. Hit the ramps for the high ones" : goal == Goal.LastCar ? (G.match && G.matchTeams ? (Net.On ? "Wreck the other team" : "Wreck the red team") : "Everyone fights everyone. Be the last one moving") : goal == Goal.Boss ? (run.finale ? "Magnus Vance is in the mech. Finish it. " : "Wreck the boss. ") + "Its glowing rear panel takes extra damage" : goal == Goal.WipeOut ? "Wreck the whole gang" : goal == Goal.HoldOut ? "Survive until the timer runs out" : "Destroy the fuel depots. The gang won't stop coming"; } }
        public string Status { get { return Net.Foes ? "WRECK " + Net.Hero : goal == Goal.Convoy ? "HAULER " + (haul ? Mathf.CeilToInt(100 * haul.health / haul.maxHealth) + "%" : "") + "   " + Mathf.CeilToInt(Mathf.Max(0, timer)) : goal == Goal.Range ? "TARGETS " + TargetRange.Hit + "/" + TargetRange.Total + "   " + Mathf.CeilToInt(Mathf.Max(0, timer)) : goal == Goal.LastCar ? DerbyStatus : goal == Goal.Boss ? (run.finale ? "WRECK THE MECH" : "WRECK THE BOSS") : goal == Goal.HoldOut ? "SURVIVE  " + Mathf.CeilToInt(Mathf.Max(0, timer)) : goal == Goal.Demolition ? depots.Count + (depots.Count == 1 ? " DEPOT LEFT" : " DEPOTS LEFT") : Left + (Left == 1 ? " RIVAL LEFT" : " RIVALS LEFT"); } }
        int Left { get { return netLeft >= 0 ? netLeft : G.EnemiesAlive + pending + elites + Mathf.CeilToInt(Mathf.Max(0, budget) / AvgCost); } }
        float AvgCost { get { float s = 0; int n = 0; foreach (var k in EnemyKind.All) if (k.minDepth <= depth) { s += k.cost; n++; } return s / n; } }

        void PlaceDepots()
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 best = Vector3.zero; float bd = -1; for (int k = 0; k < 24; k++) { var p = G.arena.nav.Random(); if (G.arena.OnTrack(p.x, p.z, 3)) continue; float m = Vector3.Distance(p, G.arena.playerStart); foreach (var d in depots) m = Mathf.Min(m, Vector3.Distance(p, d.transform.position)); if (m > bd) { bd = m; best = p; } }
                var go = new GameObject("Depot"); go.transform.SetParent(G.arena.transform, false); go.transform.position = best; var red = Assets.Flat(0xD9432C);
                var tank = Geo.Cylinder(1.7f, 4.4f, 18); Geo.Obj("Tank", tank, red, go.transform, Vector3.up * 2.2f, Quaternion.identity); Geo.Obj("Band", Geo.Cylinder(1.74f, .8f, 18), Assets.Surface("hazard", Color.white), go.transform, Vector3.up * 2.4f, Quaternion.identity); Geo.Obj("Cap", Geo.Cylinder(1.7f, .6f, 18, .6f), red, go.transform, Vector3.up * 4.7f, Quaternion.identity); Geo.Obj("Lamp", Geo.Cylinder(.3f, .5f, 8), Assets.Surface("", new Color(1, .2f, .1f), 0, 0, 5), go.transform, Vector3.up * 5.2f, Quaternion.identity);
                var c = go.AddComponent<CapsuleCollider>(); c.center = Vector3.up * 2.2f; c.radius = 1.7f; c.height = 5; var t = go.AddComponent<Destructible>(); t.depot = true; t.hp = t.maxHp = 130 * (1 + depth * .07f) * Net.Tough(.6f); depots.Add(t);
            }
        }
        public Destructible NearestDepot(Vector3 p) { Destructible b = null; float bd = 1e9f; foreach (var d in depots) if (d && (d.transform.position - p).sqrMagnitude < bd) { bd = (d.transform.position - p).sqrMagnitude; b = d; } return b; }
        public void DepotDown(Destructible d) { depots.Remove(d); HUD.Toast(depots.Count == 0 ? "ALL DEPOTS DOWN" : "DEPOT DOWN", new Color(1, .6f, .2f)); ScrapBit.Burst(d.transform.position, 6 + run.act * 3); }

        void Update()
        {
            if (Net.Fight && (G.match || Net.Follows) || !G.Fighting || done || Net.Swapping) return; float dt = Time.deltaTime; next -= dt;
            if (goal == Goal.Range) { timer -= dt; if (TargetRange.Left <= 0 || timer <= 0) { done = true; G.Cleared(); } return; } if (goal == Goal.HoldOut || goal == Goal.Convoy && haul) timer -= dt; Track(dt);
            bool over = goal == Goal.LastCar ? derbyIn && pending == 0 && G.HostilesAlive == 0 : goal == Goal.Boss ? boss == null && pending == 0 && bossSpawned || boss != null && !boss.Alive : goal == Goal.HoldOut ? timer <= 0 : goal == Goal.Convoy ? caught || timer <= 0 || haulOut && pending == 0 && !haul : goal == Goal.Demolition ? depots.Count == 0 : budget <= 0 && elites <= 0 && pending == 0 && G.EnemiesAlive == 0;
            if (over) { done = true; foreach (var v in G.vehicles.ToArray()) if (v && !v.isPlayer && v.Alive && v.team != 0 && (v != haul || caught)) v.SelfDestruct(); G.Cleared(); return; }
            if (goal == Goal.Convoy && !haulOut) { haulOut = true; next = 1.5f; StartCoroutine(Drop(EnemyKind.Hauler, false)); return; }
            if (ambush && !sprung) { sprung = true; int n = Mathf.Min(4 + depth / 5, Mathf.CeilToInt(Cap) + 1); for (int i = 0; i < n && budget > 0; i++) { var ak = Pick(); budget -= ak.cost; StartCoroutine(Drop(ak, false, 1, true)); } return; }
            if (goal == Goal.Boss) { if (!bossSpawned) SpawnBoss(); return; }
            if (goal == Goal.LastCar)
            {   // every rival is on its own side, so they thin each other out
                if (derbyIn) return; derbyIn = true; int n = Mathf.Min(12, Mathf.Clamp(4 + depth / 5 + (bet ? 1 : 0), 4, 7) + Net.Crowd); for (int i = 0; i < n; i++) { EnemyKind dk; do dk = Pick(); while (dk.bomb || dk.role != Role.None); StartCoroutine(Drop(dk, false, i + 1)); } return;
            }
            int alive = G.EnemiesAlive + pending; bool endless = goal != Goal.WipeOut; if (next > 0 || alive >= Cap || !endless && budget <= 0 && elites <= 0) return;
            next = (endless ? Mathf.Lerp(2.6f, 1.3f, depth / 20f) : alive < 2 ? .35f : 1.5f) / Net.Tough(.6f); bool el = elites > 0 && (budget < startBudget * .5f || type == NodeType.Elite); if (el) elites--; var k = Pick(el); if (!el && !endless) budget -= k.cost; StartCoroutine(Drop(k, el));
        }

        /// <summary>The tracker bad part: every nine seconds a shell for whoever carries it, for as long as there is a gang to fire it.</summary>
        void Track(float dt)
        {
            if ((track -= dt) > 0) return; track = 9; Vehicle by = null; foreach (var v in G.vehicles) if (v && v.Alive && !v.isPlayer && !v.human && v.team != 0) by = v; if (!by) return;
            foreach (var h in G.Humans()) if (h.Alive && h.team == 0 && h.mods.tracked) StartCoroutine(Strike(h.transform.position + h.car.Body.linearVelocity * .95f, 6, h.maxHealth * .085f, by));
        }

        EnemyKind Pick(bool plain = false)
        {
            float left = goal == Goal.WipeOut ? Mathf.Max(1, budget) + 1 : 99; for (int i = 0; i < 60; i++) { var k = EnemyKind.All[rnd.Next(EnemyKind.All.Length)]; if (k.minDepth > depth || k.cost > left) continue; if (k.cost <= 1.5f && rnd.NextDouble() < depth * .03f) continue; if (k.role != Role.None) { if (plain) continue; int q = (int)k.role; bool taken = Time.time < lone[q]; if (Crafty.Lone(k.role)) foreach (var o in G.vehicles) taken |= o && o.Alive && o.role == k.role; if (taken) continue; lone[q] = Time.time + 6; } return k; } return EnemyKind.All[0];
        }

        Vector3 Spot(float min, float max)
        {
            var near = G.Prey(); var p = (near ? near : G.player).transform.position; Vector3 best = G.arena.nav.Random(); float off = 1e9f; for (int i = 0; i < 240; i++) { var q = G.arena.nav.Random(); float d = Vector3.Distance(p, q); bool clear = true; foreach (var v in G.vehicles) if (v && Vector3.Distance(v.transform.position, q) < 8) clear = false; if (!clear) continue; if (d > min && d < max) return q; float o = d < min ? (min - d) * 3 : d - max; if (o < off) { off = o; best = q; } /* the nearest miss, never across the map */ } return best;
        }

        /// <summary>Marks the landing spot, then drops the car in, so nothing ever appears on top of the player unannounced.</summary>
        /// <summary>Admin panel: where the next dropped car lands, instead of a random spot.</summary>
        public static Vector3? SpawnAt;
        public IEnumerator Drop(EnemyKind k, bool elite, int side = 1, bool close = false)
        {
            int pilot = Net.Pilot; Net.Pilot = -1; pending++; var p = SpawnAt ?? (close ? Spot(22, 44) : Spot(34, 85)); SpawnAt = null; yield return Beacon(p, elite ? new Color(1, .25f, .9f) : new Color(1, .35f, .2f), 1.1f); pending--; if (!G.Fighting || done) yield break; var T = GameTuning.I;
            string affix = elite ? EnemyKind.Affix[rnd.Next(EnemyKind.Affix.Length)] : ""; var m = new Mods { damage = (T.enemyDamage + T.damagePerRow * depth) * (1 + T.damagePerHeat * run.heat) * k.dmg * (elite ? 1.3f : 1), speed = k.speed, recharge = .8f + depth * .02f }; m.damage *= Coop.EnemyDamage; float hp = Coop.EnemyArmor * k.hp * T.enemyArmor * (1 + T.armorPerRow * depth) * (1 + T.armorPerHeat * run.heat) * (elite ? 2.6f : 1);
            if (affix == "ARMORED") m.taken = .62f; else if (affix == "FRENZIED") { m.speed *= 1.18f; m.accel = 1.3f; m.recharge *= 2; } else if (affix == "BLAZING") { m.trail = 1; m.burn = .08f; m.turbo = 4; } else if (affix == "MENDING") m.regen = hp * .04f;
            hp *= Net.Grudge; m.damage *= Net.Grudge; if (pilot >= 0) { hp *= Net.PilotArmor; m.damage *= Net.PilotDamage; } var v = Make(T.vehicles[k.car], GameTuning.Paints[elite ? 6 : goal == Goal.LastCar ? side % 8 : k.paint], p, elite ? affix + " " + k.name.ToUpper() : k.name, m, hp, side); v.role = k.role; v.elite = elite; v.affix = affix; v.hasGun = k.gun || elite || pilot >= 0; v.worth = k.cost * (elite ? 3 : 1); if (k.weapon >= 0) v.Give(k.weapon, 1); else if (pilot >= 0) v.Give((int)v.def.weapon, 1); else if (elite) v.Give(run.act > 0 && rnd.NextDouble() < .4 ? rnd.Next(GameTuning.Base, GameTuning.Guns) : (int)v.def.weapon, 1);
            Net.Spawned(v, k.heli, k.harpoon); Crafty.Fit(v, k.role); if (pilot >= 0) { Net.I.Hand(v, k, pilot); yield break; } if (k.heli > 0) { Heli.Fit(v, k.heli); yield break; } if (k.harpoon) HarpoonGun.Fit(v); var ai = v.gameObject.AddComponent<AIDriver>(); ai.Init(v, k); ai.style = k.near <= 0 ? Style.Rammer : k.near > 25 ? Style.Sniper : Style.Balanced; ai.fireDelay = Mathf.Lerp(4.2f, 2.2f, depth / 20f) * (affix == "FRENZIED" ? .5f : 1);
        }
        Vehicle Make(VehicleDef d, Color c, Vector3 p, string name, Mods m, float hp, int side = 1)
        {
            var to = G.player.transform.position - p; to.y = 0; var v = Vehicle.Spawn(d, c, p + Vector3.up * 6, Quaternion.LookRotation(to.sqrMagnitude < 1 ? Vector3.forward : to), name, false, m, hp, side, KitOf(d)); v.car.Body.linearVelocity = Vector3.down * 12; G.vehicles.Add(v); return v;
        }
        static int KitOf(VehicleDef d) { int i = System.Array.IndexOf(GameTuning.I.vehicles, d); return i >= 0 && i < PackModel.Kit.Length ? PackModel.Kit[i] : -1; } // new cars and the mech have no Deadlock body
        /// <summary>Admin panel: the next boss spawned is the mech, whatever the act.</summary>
        public static bool ForceMech;
        public IEnumerator Beacon(Vector3 p, Color c, float time)
        {
            Net.Lit(p, c, time); var go = Geo.Obj("Beacon", Geo.Cylinder(1.6f, 30, 16), Assets.Beam(c), null, p + Vector3.up * 15, Quaternion.identity); AudioMan.Play("lock", p, .5f, .8f); for (float t = 0; t < time; t += .28f) { FX.Ring(p, 9, c, .4f); go.transform.localScale = new Vector3(1 - t / time * .7f, 1, 1 - t / time * .7f); yield return new WaitForSeconds(.28f); } Destroy(go); FX.Dust(p, 8, 2);
        }

        // ---- boss
        bool bossSpawned; int backup; float callT; int phase; float ability = 5, swap = 4, pulse = 9;
        void SpawnBoss()
        {
            bossSpawned = true; int a = ForceMech ? EnemyKind.BossName.Length - 1 : run.Boss; ForceMech = false; var T = GameTuning.I; var m = new Mods { damage = (T.enemyDamage * 1.25f + T.damagePerRow * depth) * (1 + T.damagePerHeat * run.heat), recharge = 1.5f, speed = 1.12f, accel = 1.2f, ram = 1.4f, turbo = 2, mines = 20 }; m.damage *= Coop.EnemyDamage; float hp = (Net.Road ? Net.BossArmor : Coop.EnemyArmor) * EnemyKind.BossHp[a] * (1 + T.armorPerHeat * run.heat);
            bool mech = a == EnemyKind.BossName.Length - 1; /* the last boss is Magnus in the mech */
            boss = Make(mech ? MechBoss.Def : T.vehicles[EnemyKind.BossCar[a]], GameTuning.Paints[8], SpawnAt ?? Spot(48, 95), EnemyKind.BossName[a], m, hp); if (mech) boss.gameObject.AddComponent<MechWalker>().Setup(boss); boss.boss = true; boss.worth = 12 + a * 6; int[][] w = { new[] { 3, 1 }, new[] { 2, 0, 1 }, new[] { 5, 4, 3 }, new[] { 5, 4, 3 } }; foreach (int i in w[a]) boss.Give(i, 1);
            var ai = boss.gameObject.AddComponent<AIDriver>(); ai.Init(boss, new EnemyKind { name = "Boss", near = 15, gun = true }); ai.fireDelay = 1.8f - a * .25f; StartCoroutine(Brain()); WeakPoint(boss); Net.Spawned(boss, 0, false); Net.BossUp(boss, mech);
        }
        /// <summary>The glowing panel at the back.</summary>
        public static void WeakPoint(Vehicle boss)
        {
            var rb = boss.rig.bounds; Geo.Obj("Weak point", Geo.Box(new Vector3(rb.size.x * .6f, .6f, .22f)), Assets.Surface("", new Color(1, .12f, .06f), .2f, 0, 5), boss.transform, new Vector3(0, rb.center.y, rb.min.z - .1f), Quaternion.identity);
        }
        /// <summary>Sends in the cars the boss has called, a few at a time, so the fight stays about him.</summary>
        void Backup(float dt)
        {
            callT -= dt; if (backup <= 0 || callT > 0) return; int near = pending; foreach (var v in G.vehicles) if (v && v.Alive && !v.isPlayer && v != boss && v.team != 0) near++;
            if (near >= GameTuning.I.bossGuards + Net.Extra) return; backup--; callT = .5f; StartCoroutine(Drop(Pick(), false));
        }
        IEnumerator Brain()
        {
            while (boss && boss.Alive && !done)
            {
                yield return null; if (!G.Fighting) continue; float f = boss.health / boss.maxHealth; ability -= Time.deltaTime; swap -= Time.deltaTime; pulse -= Time.deltaTime; if (pulse <= 0) { pulse = f < .4f ? 7 : 11; StartCoroutine(Shockwave()); } if (swap <= 0) { swap = 4; if (!boss.remote && !boss.isPlayer) boss.Cycle(1); }
                if (phase < 3 && f < .75f - phase * .25f) { phase++; HUD.Toast(boss.driver + " CALLS FOR BACKUP", new Color(1, .3f, .2f)); Net.Note(boss.driver + " CALLS FOR BACKUP", new Color(1, .3f, .2f)); backup += 2 + (run.act + phase) / 3 + Net.Extra; }
                Backup(Time.deltaTime);
                if (ability <= 0 && G.EnemiesAlive > 0) { ability = Mathf.Lerp(6f, 9f, f); int n = 4 + run.act * 2 + phase; for (int i = 0; i < n; i++) { var pl = G.Prey(); if (!pl) break; var off = i == 0 ? Vector2.zero : Random.insideUnitCircle * 15; StartCoroutine(Strike(pl.transform.position + pl.car.Body.linearVelocity * .85f + new Vector3(off.x, 0, off.y), 5.5f, 55 * boss.mods.damage)); yield return new WaitForSeconds(.16f); } }
            }
        }
        /// <summary>Deadlock's boss move: a ring follows the boss as a warning, then everything inside it is hit. Cover blocks it.</summary>
        public IEnumerator Shockwave()
        {
            Net.Waved(); const float R = 17, Warn = 1.7f; var ring = Geo.Obj("Shockwave", Geo.Cylinder(R, .06f, 40), Assets.Beam(new Color(1, .25f, .05f)), null, boss.transform.position, Quaternion.identity); AudioMan.Play("lock", boss.Center, 1, .6f, 120); HUD.Toast("GET OUT OF THE RING", new Color(1, .35f, .2f));
            for (float t = 0; t < Warn && boss && boss.Alive && G.Fighting; t += Time.deltaTime) { ring.transform.position = boss.transform.position + Vector3.up * .2f; ring.transform.localScale = new Vector3(.25f + .75f * t / Warn, 1, .25f + .75f * t / Warn); yield return null; }
            Destroy(ring); if (!boss || !boss.Alive || !G.Fighting) yield break; FX.Explosion(boss.Center, 9, "explosion_big"); FX.Ring(boss.transform.position, R * 2.2f, new Color(1, .5f, .2f, .9f), .5f); foreach (var p in G.Humans())
            {
            if (!p || !p.Alive || !p.car.Body) continue; var to = p.Center - boss.Center;
            if (to.magnitude > R || Physics.Linecast(boss.Center + Vector3.up, p.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore)) continue; p.car.Body.AddForce((to.normalized + Vector3.up * .5f) * 12 * p.car.Brace(12), ForceMode.VelocityChange); p.Damage(70 * boss.mods.damage, boss, p.Center, "Shockwave");
            }
        }
        /// <summary>by: who fired it, the boss when left out. Without a living shooter it only makes a show.</summary>
        public IEnumerator Strike(Vector3 p, float r, float dmg, Vehicle by = null)
        {
            if (!Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var h, 80, Layers.World, QueryTriggerInteraction.Ignore)) yield break; p = h.point; Net.Struck(p, r); var disc = Geo.Obj("Strike", Geo.Cylinder(r, .06f, 28), Assets.Beam(new Color(1, .12f, .05f)), null, p + Vector3.up * .12f, Quaternion.identity);
            for (float t = 0; t < 1.15f; t += Time.deltaTime) { disc.transform.localScale = new Vector3(t / 1.15f, 1, t / 1.15f); yield return null; } Destroy(disc); if (!G.Fighting) yield break; FX.Explosion(p + Vector3.up * .5f, r * 1.1f); if (!by) by = boss; if (by) Explode.Damage(p + Vector3.up * .5f, r, dmg, 7, by, by, "Artillery");
        }

        public void Killed(Vehicle v)
        {
            float want = v.worth * GameTuning.I.scrapPerCost * (bet ? 2 : 1); float give = goal == Goal.WipeOut || v.elite || v.boss || v.role == Role.Hauler ? want : Mathf.Min(want, pool); pool -= give; int s = Mathf.RoundToInt(give / (v.boss ? 1 : Net.Tough(Net.Gang)) * G.player.mods.scrap * Random.Range(.85f, 1.15f)); if (s > 0) ScrapBit.Burst(v.Center, s);
            if (!Net.Follows && (v.elite || Random.value < .06f)) { var drop = Pickup.Create(G.player.Flats > 0 && Random.value < .5f ? PickupKind.Tire : PickupKind.Health, 0, v.transform.position); drop.transform.SetParent(G.arena.transform, true); Net.Dropped(drop); }
        }
    }
}
