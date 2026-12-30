using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    /// <summary>How a rival likes to fight. Brought over from Deadlock.</summary>
    public enum Style { Rammer, Sniper, Survivor, Balanced }

    public class Standing { public string name, car; public int kills, place, team; public float damage; public bool you, human, gone; public Vehicle v; /* online: the car number, whose it is, lives lost, and what to build it from */ public int id = -1, owner = -1, deaths; public CarSpec spec; }

    /// <summary>Deathmatch: one arena, every car for itself or two teams, last one rolling wins.</summary>
    public partial class GameManager
    {
        public static readonly string[] Drivers = { "Rusty Nell", "Deacon Dent", "Mad Marge", "Gasket", "Lugnut Lou", "The Notary", "Skidmark Stan", "Dizzy", "Clutch", "Big Torque", "Wrench Wendy", "Hubcap", "Sister Diesel", "Crankshaft" };
        public static readonly string[] Skill = { "ROOKIE", "VETERAN", "MANIAC" };
        public bool match, matchTeams; public int matchArena = 3, matchCars = 6, matchSkill = 1, matchPlace; public readonly List<Standing> roster = new List<Standing>(); int streak; float streakT;

        /// <summary>True whenever rivals are also fighting each other.</summary>
        public bool Derby { get { return enc && enc.goal == Goal.LastCar; } }
        public int HostilesAlive { get { int n = 0; foreach (var v in vehicles) if (v && v.Alive && v.team != myTeam) n++; return n; } }
        public int CarsAlive { get { int n = 0; foreach (var v in vehicles) if (v && v.Alive) n++; return n; } }
        public int TargetedBy(Vehicle who, AIDriver except) { int n = 0; foreach (var v in vehicles) { if (!v || !v.Alive) continue; var a = v.GetComponent<AIDriver>(); if (a && a != except && a.Enemy == who) n++; } return n; }

        public void StartMatch()
        {
            StopAllCoroutines(); Time.timeScale = 1; Clear(); Highlights.Reset(); match = true; phase = Phase.Intro; matchTime = 0; streak = 0; chromeEarned = 0; roster.Clear(); var T = GameTuning.I;
            // a throwaway run keeps the HUD and pause screen working; it is never saved, so a campaign in progress is safe
            run = new RunState { seed = Random.Range(1, 99999999), car = car, paint = paint }; run.weapons[(int)T.vehicles[car].weapon] = 1; node = new MapNode { type = NodeType.Fight }; PlayerPrefs.SetInt("lastCar", car);
            DropArena(); SetArena(Arena.Build(matchArena)); arena.SpawnPickups(); arena.SpawnExtras(); Jumbotron.Build(arena); var spots = Spots(matchCars);
            player = Vehicle.Spawn(T.vehicles[car], GameTuning.Paint(paint), spots[0] + Vector3.up * .6f, Inward(spots[0]), "YOU", true, new Mods(), run.MaxHealth, 0, MyKit(car)); player.starter = Career.Starter(car); player.Give(player.starter, 1); player.gameObject.AddComponent<PlayerDriver>(); Enlist(player);
            var names = new List<string>(Drivers); int prev = car, half = matchCars / 2;
            for (int i = 1; i < matchCars; i++)
            {
                int c = Random.Range(0, T.vehicles.Length); if (c == prev) c = (c + 1) % T.vehicles.Length; prev = c; int n = Random.Range(0, names.Count), team = matchTeams ? (i < half ? 0 : 1) : i, pc = matchTeams ? (team == 0 ? 2 : 0) : i % 8 == paint ? 9 : i % 8; var style = (Style)Random.Range(0, 4);
                var m = new Mods { damage = T.matchDamage[matchSkill], recharge = .9f + matchSkill * .15f }; var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[pc], spots[i] + Vector3.up * .6f, Inward(spots[i]), names[n], false, m, T.vehicles[c].armor * T.armorScale * T.matchArmor[matchSkill], team, c < PackModel.Kit.Length ? PackModel.Kit[c] : -1); /* the newer cars have no second body */
                names.RemoveAt(n); v.Give((int)v.def.weapon, 1); if (matchSkill > 0 && Random.value < .12f * matchSkill) { v.starter = Random.Range(GameTuning.Base, GameTuning.Guns); v.Give(v.starter, 1); } var ai = v.gameObject.AddComponent<AIDriver>(); ai.Init(v, new EnemyKind { name = v.driver, near = AIDriver.Near(style), gun = true }); ai.style = style; ai.fireDelay = 3.2f - matchSkill * .7f; Enlist(v);
            }
            enc = Encounter.CreateMatch(this); cam.target = player; cam.Snap(); Menu.I.Hide(); HUD.Show(true); HUD.I.Bind(player); AudioMan.Music(Song(matchArena)); Highlights.Fight(arena); StartCoroutine(MatchIntro());
        }
        void Enlist(Vehicle v) { vehicles.Add(v); roster.Add(new Standing { name = v.driver, car = v.def.name, team = v.team, you = v.isPlayer, v = v }); }
        /// <summary>The body picked in the garage: -1 for the original car.</summary>
        public static int MyKit(int c) { return c < PackModel.Kit.Length && PlayerPrefs.GetInt("kit" + c, 0) == 1 ? PackModel.Kit[c] : -1; }
        static Quaternion Inward(Vector3 p) { p.y = 0; return Quaternion.LookRotation(p.sqrMagnitude < 1 ? Vector3.forward : -p); }

        /// <summary>Evenly spread start points. In team mode the first half of the list shares one side of the arena.</summary>
        List<Vector3> Spots(int total)
        {
            float off = Random.value * 6.283f; var spots = new List<Vector3>();
            for (int i = 0; i < total; i++)
            {
                Vector3 best = Vector3.zero; float bd = -1;
                for (int k = 0; k < 14; k++) { float a = off + (i + Random.Range(-.3f, .3f)) / total * 6.283f, d = arena.half * Random.Range(.6f, .88f); var p = arena.nav.Nearest(new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d)); float m = 1e6f; foreach (var q in spots) m = Mathf.Min(m, (q - p).sqrMagnitude); if (m > bd) { bd = m; best = p; } }
                spots.Add(best);
            }
            return spots;
        }

        IEnumerator MatchIntro()
        {
            HUD.Title(enc.Title, Arena.Names[arena.id] + "   ·   " + enc.Brief); yield return new WaitForSeconds(1.2f);
            for (int i = 3; i > 0; i--) { HUD.Big(i.ToString(), .8f); AudioMan.UI("count"); yield return new WaitForSeconds(.75f); }
            HUD.Big("WRECK 'EM", 1.1f); AudioMan.UI("go"); phase = Phase.Fight;
        }

        /// <summary>Kill feed, standings and streaks for a deathmatch.</summary>
        void MatchDeath(Vehicle v, Vehicle by, string src)
        {
            if (Net.Fight) { ScoreDeath(v, by); return; }
            foreach (var s in roster) if (s.v == v) { s.place = CarsAlive + 1; s.kills = v.kills; s.damage = v.damageDealt; }
            if (by != null && by.isPlayer)
            {
                run.kills++; HUD.Kill(v);
            }
        }

        void FinishMatch(bool win)
        {
            phase = Phase.Over; foreach (var s in roster) if (s.v && s.v.Alive) { if (!Net.On) s.kills = s.v.kills; s.damage = s.v.damageDealt; s.place = 1; }
            int alive = 0; foreach (var s in roster) if (s.place == 1) alive++; matchPlace = 1; foreach (var s in roster) if (s.you) matchPlace = win ? 1 : s.place;
            roster.Sort((a, b) => a.place != b.place ? a.place.CompareTo(b.place) : b.damage.CompareTo(a.damage)); if (Net.On) { Rank(winner); foreach (var s in roster) if (s.you) matchPlace = win ? 1 : s.place; } chromeEarned = Mathf.RoundToInt((run.kills * 4 + (win ? 25 : 0)) * (1 + .25f * matchSkill)); Chrome += chromeEarned; Career.Add("chrome", chromeEarned); if (win) Career.Add("dm"); PlayerPrefs.Save(); HUD.Show(false); if (Net.On) Menu.I.MatchResults(win); else Highlights.Reel(() => Menu.I.MatchResults(win));
        }
    }

    public partial class AIDriver
    {
        public Style style = Style.Balanced; public Vehicle Enemy { get { return enemy; } } float lockT, retreatT, nextRetreat;
        public static float Near(Style s) { return s == Style.Rammer ? 0 : s == Style.Sniper ? 32 : s == Style.Survivor ? 18 : 13; }

        /// <summary>Deadlock's target choice: close, hurt, visible and already-hunted rivals score higher; crowded ones score lower.</summary>
        Vehicle PickTarget()
        {
            var G = GameManager.I; if (enemy != null && enemy.Alive && enemy.team != v.team && Time.time < lockT) return enemy; Vehicle best = null; float bs = -1e9f;
            foreach (var o in G.vehicles)
            {
                if (!o || !o.Alive || o.team == v.team) continue; float d = Vector3.Distance(o.transform.position, transform.position); bool sees = !Physics.Linecast(v.Center + Vector3.up * .9f, o.Center + Vector3.up * .5f, Layers.World, QueryTriggerInteraction.Ignore);
                float s = -d + (1 - o.health / o.maxHealth) * 24 + (sees ? 34 : 0) + (d < 55 ? 10 : 0) + (o == enemy ? 18 : 0) + (o == v.lastAttacker && Time.time - v.lastHitTime < 4 ? 22 : 0) - G.TargetedBy(o, this) * 24; if (s > bs) { bs = s; best = o; }
            }
            lockT = Time.time + 1.2f; return best;
        }

        void ThinkDerby()
        {
            enemy = PickTarget(); goalPickup = false; float hp = v.health / v.maxHealth; bool low = hp < (style == Style.Survivor ? .5f : .28f);
            Pickup want = null; float bs = low ? 110 : style == Style.Rammer ? 22 : 34;
            foreach (var p in Pickup.All)
            {
                if (!p.Ready || p.kind == PickupKind.Health && hp > .7f || p.kind == PickupKind.Tire && v.Flats == 0 || p.kind == PickupKind.Turbo && v.car.turbo > 60 || p.kind == PickupKind.Mines && v.mines > 3) continue; float d = Vector3.Distance(p.transform.position, transform.position) * (p.kind == PickupKind.Tire ? .4f : low && p.kind != PickupKind.Health ? 3 : 1); if (d < bs) { bs = d; want = p; }
            }
            int top = -1; for (int i = 0; i < GameTuning.Guns; i++) if (v.Charges(i) > 0 && (top < 0 || v.charge[i] > v.charge[top])) top = i; if (top >= 0 && v.Charges(v.current) == 0) v.Select(top);
            if (want != null) { goal = want.transform.position; goalPickup = true; return; } if (enemy == null) { Attack(); return; }
            if (low && Time.time > nextRetreat) { retreatT = Time.time + 2.8f; nextRetreat = Time.time + 10; }
            if (Time.time < retreatT)
            {   // break away to whichever nearby spot is furthest from the attacker
                float best = -1e9f; for (int i = 0; i < 8; i++) { var q = GameManager.I.arena.nav.Random(); float s = Vector3.Distance(q, enemy.transform.position) - Vector3.Distance(q, transform.position) * .6f; if (s > best) { best = s; goal = q; } } think = 1; return;
            }
            Attack();
        }
    }

    public partial class Arena
    {
        /// <summary>Deadlock's street grid: 24 blocks, alleys, a central plaza, and garages whose roofs you can drive onto.</summary>
        void City()
        {
            const int N = 3; const float P0 = 46, S = 26; half = P0 * (N + .5f) + 10; DustColor = new Color(.5f, .48f, .6f);
            Sky();
            B(0, -2, 0, 2400, 2, 2400, asphalt); Walls(4.5f, concrete, hazard); var line = Assets.Surface("", new Color(.9f, .68f, .22f)); var white = Assets.Surface("", new Color(.8f, .8f, .84f)); var garage = Assets.Surface("concrete", new Color(.62f, .5f, .58f));
            for (int i = 0; i < 34; i++) { float a = i / 34f * 6.283f, d = half * 1.42f + 40 + rnd.Next(40); B(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d, 24, 24 + rnd.Next(60), 24, Assets.Surface("facade", new Color(.3f, .28f, .4f), .2f, 0, 2.2f), 0, false); }
            for (int i = -N; i <= N; i++) for (int j = -N; j <= N; j++)
                {
                    if (i == 0 && j == 0) continue; float x = i * P0, z = j * P0; int near = Mathf.Abs(i) + Mathf.Abs(j); var tint = new Color(.42f + rnd.Next(4) * .07f, .4f + rnd.Next(4) * .06f, .5f + rnd.Next(3) * .08f);
                    if (Mathf.Abs(i) == N || Mathf.Abs(j) == N)
                    {   // the outer ring is looser: towers, ramps and cover with wide streets between
                        bool cor = Mathf.Abs(i) == N && Mathf.Abs(j) == N; if (cor) { Barrels(x * .96f, z * .96f, 3); P(i == j ? PickupKind.Turbo : PickupKind.Weapon, x * .9f, z * .9f, (WeaponId)rnd.Next(6)); continue; }
                        int o = rnd.Next(5); if (o < 2 && i != 0 && j != 0) Block(x, z, S - 6, S - 6, 16 + rnd.Next(6) * 5, tint); else Module(o <= 2 ? 7 : o == 3 ? 3 : 5, x, z, Mathf.Abs(j) == N ? 90 : 0); continue;
                    }
                    if (near == 3) { bool alongX = Mathf.Abs(i) == 2; for (int s = -1; s <= 1; s += 2) { float h = 14 + rnd.Next(5) * 5; if (alongX) Block(x, z + s * 8.5f, S - 2, 8, h, tint); else Block(x + s * 8.5f, z, 8, S - 2, h, tint); } }
                    else if (Mathf.Abs(i) == 1 && Mathf.Abs(j) == 1)
                    {   // parking garage: ramp on the plaza side, jump off the far edge
                        B(x, 0, z + j * 6, S, 5, 14, garage); R(x, 0, z - j * 7, 10, 5, 12, j > 0 ? 0 : 180, metal); B(x - 9, 5, z + j * 12.6f, 7, .9f, .6f, steel); B(x + 9, 5, z + j * 12.6f, 7, .9f, .6f, steel); Barrels(x + i * 10, z + j * 2, 2, 5); Crate(x - i * 9, z - j * 8); Crate(x - i * 9, z - j * 5);
                    }
                    else Block(x, z, S - 3, S - 3, 20 + rnd.Next(7) * 5, tint);
                }
            for (int r = -2 * N - 1; r <= 2 * N + 1; r += 2)
            {
                float p = r * P0 / 2; for (int k = -18; k <= 18; k++) { float q = k * 9; float e = Mathf.Repeat(q + P0 * 2.5f, P0); if (e < 8 || e > P0 - 8) continue; B(p, 0, q, .3f, .02f, 4, line, 0, false); B(q, 0, p, 4, .02f, .3f, line, 0, false); }
            }
            for (int s = -1; s <= 1; s += 2) for (int t = -1; t <= 1; t += 2)
                {
                    for (int k = -2; k <= 2; k++) { B(s * 23 + k * 2.2f, 0, t * 11, 1.1f, .02f, 3.4f, white, 0, false); B(s * 11, 0, t * 23 + k * 2.2f, 3.4f, .02f, 1.1f, white, 0, false); }
                    B(s * 9, 0, t * 9, 8, 1.6f, 1.4f, hazard, s * t * 45); Lamp(s * 32, t * 32 - t * 18, s * t > 0 ? new Color(1, .45f, .7f) : new Color(.4f, .8f, 1), 11, 1300, 46); Lamp(s * 79, t * 79, s * t > 0 ? new Color(.4f, .8f, 1) : new Color(1, .72f, .4f), 12, 1500, 50);
                    Barrels(s * 62, t * 76, 3); Barrels(s * 108, t * 30, 3); Junk(rnd.Next(6), s * 119, 0, t * 70, new Vector3(0, 8 * t, 0)); Junk(rnd.Next(6), s * 30, 0, t * 119, new Vector3(0, 95, 0));
                    P(PickupKind.Weapon, s * 46, t * 52, s > 0 ? (t > 0 ? WeaponId.Cannon : WeaponId.Mortar) : t > 0 ? WeaponId.MissileRack : WeaponId.Rotary); P(PickupKind.Weapon, s * 69, t * 23, t > 0 ? WeaponId.RocketPods : WeaponId.TwinGuns);
                }
            Barrels(0, 0, 6);
            P(PickupKind.Health, 23, -69); P(PickupKind.Health, -23, 69); P(PickupKind.Health, 115, 115); P(PickupKind.Health, -115, -115); P(PickupKind.Turbo, 69, 115); P(PickupKind.Turbo, -69, -115); P(PickupKind.Mines, 115, -69); P(PickupKind.Mines, -115, 69);
            P(PickupKind.Weapon, 115, 0, WeaponId.MissileRack); P(PickupKind.Weapon, -115, 0, WeaponId.Cannon); P(PickupKind.Weapon, 0, 115, WeaponId.Rotary); P(PickupKind.Weapon, 0, -115, WeaponId.Mortar);
        }
    }
}
