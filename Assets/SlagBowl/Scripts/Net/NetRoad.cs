using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    /// <summary>What a player brings to a fight of the online run: the car and everything bolted on to it.</summary>
    public class NetRig { public int slot, car, kit = -1, flats, panels; public Color paint; public string name = ""; public float hp = 1; public List<string> ups = new List<string>(), bad = new List<string>(); public int[] weapons = new int[GameTuning.Guns]; }

    /// <summary>
    /// The online co-op run. The road is shared: one seed, one map, the host picks the way. What you own is yours: every machine keeps its own RunState with its own scrap,
    /// upgrades, guns and damage, and rolls its own rewards. Nobody moves on until everybody is done. In a fight the rivals, the boss and the crane live on the host's machine.
    /// </summary>
    public partial class Net
    {
        /// <summary>In an online run, on the map and in the shops too.</summary>
        public static bool Road { get { return On && I.road; } }
        /// <summary>In a fight whose rivals and dangers another machine runs.</summary>
        public static bool Follows { get { return Fight && !I.host; } }
        /// <summary>Tougher rivals for more players: 1 alone or offline, and this much more for each extra player.</summary>
        public static float Tough(float each) { return 1 + each * Extra * (Crew ? .6f : 1); }
        /// <summary>Players in this fight beyond the first. Everyone counts alike, because the fight's own list is what counts.</summary>
        public static int Extra { get { return !Road || I.mode == 2 ? 0 : I.mode == 1 ? Mathf.Max(0, I.players.Count - 1) : Mathf.Max(0, (Fight && I.fight != null && I.fight.road ? Mathf.Min(I.fight.rigs.Count, I.host ? Mathf.Max(1, I.players.Count) : 9) : I.players.Count) - 1); } }
        /// <summary>What the host picked in the lobby: 0 standard, 1 hard, 2 brutal.</summary>
        public int grit; public static readonly string[] GritName = { "STANDARD", "HARD", "BRUTAL" }; static readonly float[] GritArmor = { 1, 1.25f, 1.5f }, GritDamage = { 1, 1.25f, 1.55f };
        public bool host_ { get { return host; } } static int Grit { get { return Road ? Mathf.Clamp(I.grit, 0, 2) : 0; } }
        public static float RivalArmor { get { return Tough(.35f) * GritArmor[Grit]; } } public static float RivalDamage { get { return Tough(.18f) * GritDamage[Grit]; } }
        /// <summary>There is one boss for everybody, so he carries nearly a whole share of armor for each extra player.</summary>
        public static float BossArmor { get { return Tough(.85f) * GritArmor[Grit]; } }
        /// <summary>Bigger gangs, and more of them at once.</summary>
        public const float Gang = .75f; public static int Crowd { get { return Extra * 2 + Grit; } }
        bool road, betIn; readonly HashSet<int> done = new HashSet<int>(); readonly Dictionary<int, NetRig> rigs = new Dictionary<int, NetRig>(); float clock; int nextCar;
        /// <summary>Who is ready to go on, one bit per seat.</summary>
        public int Ready4 { get; private set; }

        // ---- the road
        public void StartRoad(int heat, int hard, int how = 0) { if (!host) return; grit = hard; mode = how; hero = FirstHero(); int seed = Random.Range(1, 99999999); Begin(M.Road); w.Int(seed); w.Byte(heat); w.Byte(hard); w.Byte(how); w.Byte(hero); All(); SendOut(); Travel(seed, heat); }
        void Travel(int seed, int heat) { road = true; fighting = false; done.Clear(); rigs.Clear(); betIn = false; Ready4 = 0; crewHp = 1; mates.Clear(); RaceFresh(); GameManager.I.RoadBegin(seed, heat); }
        public void RoadDone() { road = false; done.Clear(); rigs.Clear(); }
        public void PickNode(int row, int col) { if (!host || !road) return; Begin(M.Node); w.Byte(row); w.Byte(col); All(); GameManager.I.RoadEnter(row, col); }
        /// <summary>This player is finished with the shop, the reward or whatever the stop was.</summary>
        public void Finished(bool bet) { if (host) { Arrive(0, bet); return; } Begin(M.Ready); w.Bool(bet); All(); }
        void Arrive(int s, bool bet) { done.Add(s); betIn |= bet; Barrier(); }
        public void Bring(NetRig g) { if (host) { g.slot = 0; rigs[0] = g; Barrier(); return; } Begin(M.Rig); Put(w, g); All(); }
        void Barrier()
        {
            if (!host || !road) return; Ready4 = 0; bool all = true, geared = true; foreach (var p in players) { bool here = done.Contains(p.slot) || rigs.ContainsKey(p.slot); if (here) Ready4 |= 1 << p.slot; all &= done.Contains(p.slot); geared &= rigs.ContainsKey(p.slot); }
            Begin(M.Who); w.Byte(Ready4); All();
            if (all) { bool bet = betIn; done.Clear(); betIn = false; Ready4 = 0; Begin(M.Onward); w.Bool(bet); All(); GameManager.I.Onward(bet); }
            else if (geared && !fighting) { var f = new NetFight { road = true, seed = Random.Range(1, 99999999) }; foreach (var p in players) { var g = rigs[p.slot]; g.name = p.name; f.rigs.Add(g); } if (Crew) f.rigs = OneCar(f.rigs); rigs.Clear(); Ready4 = 0; Brawl(f); }
        }
        void Brawl(NetFight f)
        {
            fight = f; foreach (var p in players) p.loaded = false; going = false; Begin(M.Brawl); w.Int(f.seed); w.Byte(f.rigs.Count); foreach (var g in f.rigs) Put(w, g); All(); SendOut(); Load();
        }
        void ReadBrawl() { var f = new NetFight { road = true, seed = r.RInt() }; int n = r.RByte(); if (n > MaxPlayers) throw new FormatException("too many players"); for (int i = 0; i < n; i++) f.rigs.Add(TakeRig(r)); fight = f; Load(); }
        static void Put(NetBuf b, NetRig g) { b.Byte(g.slot); b.Str(g.name); b.Byte(g.car); b.SByte(g.kit); Tint(b, g.paint); b.Float(g.hp); b.Byte(g.flats); b.Byte(g.panels); for (int i = 0; i < GameTuning.Guns; i++) b.Byte(g.weapons[i]); b.Byte(g.ups.Count); foreach (var u in g.ups) b.Str(u); b.Byte(g.bad.Count); foreach (var u in g.bad) b.Str(u); }
        static NetRig TakeRig(NetBuf b)
        {
            var g = new NetRig { slot = Mathf.Min(b.RByte(), MaxPlayers - 1), name = Tidy(b.RStr()), car = Mathf.Min(b.RByte(), GameTuning.I.vehicles.Length - 1), kit = b.RSByte(), paint = Tint(b), hp = Mathf.Clamp(b.RFloat(), .02f, 1), flats = b.RByte(), panels = b.RByte() }; g.kit = KitOf(g.car, g.kit);
            for (int i = 0; i < GameTuning.Guns; i++) g.weapons[i] = Mathf.Min(b.RByte(), 9); int n = b.RByte(); for (int i = 0; i < n; i++) { string id = b.RStr(); if (Upgrade.Get(id).id == id) g.ups.Add(id); } n = b.RByte(); for (int i = 0; i < n; i++) { string id = b.RStr(); if (BadPart.Get(id) != null && !g.bad.Contains(id) && g.bad.Count < RunState.MaxBad) g.bad.Add(id); } return g;
        }

        /// <summary>Road messages. False: not one of them.</summary>
        bool OnRoad(M m)
        {
            switch (m)
            {
                case M.Road: { if (!fromHost || !joined) return true; int seed = r.RInt(), heat = Mathf.Clamp(r.RByte(), 0, 5); grit = Mathf.Clamp(r.RByte(), 0, 2); mode = Mathf.Clamp(r.RByte(), 0, 2); hero = Mathf.Min(r.RByte(), MaxPlayers - 1); Travel(seed, heat); return true; }
                case M.Node: { int row = r.RByte(), col = r.RByte(); if (fromHost && road) GameManager.I.RoadEnter(row, col); return true; }
                case M.PickAsk: { int row = r.RByte(), col = r.RByte(); if (host && road && !fighting && Villains && from == hero) GameManager.I.RoadAsked(row, col); return true; }
                case M.Heir: { int s = Mathf.Min(r.RByte(), MaxPlayers - 1), old = Mathf.Min(r.RByte(), MaxPlayers - 1), how = r.RByte(), left = r.RByte(); var at = r.RV3(); if (fromHost && road && Villains) Crown(s, old, how, left, at); return true; }
                case M.Ready: { bool bet = r.RBool(); if (host && road) Arrive(from, bet); return true; }
                case M.Who: { int k = r.RByte(); if (fromHost) Ready4 = k; return true; }
                case M.Onward: { bool bet = r.RBool(); if (fromHost && road) { Ready4 = 0; GameManager.I.Onward(bet); } return true; }
                case M.Rig: { var g = TakeRig(r); if (!host || !road) return true; g.slot = from; rigs[from] = g; Barrier(); return true; }
                case M.Brawl: if (fromHost && road) ReadBrawl(); return true;
                case M.Clear: if (fromHost && fighting) GameManager.I.RoadCleared(); return true;
                case M.AllLost: if (fromHost && fighting) GameManager.I.RoadLost(); return true;
                case M.Spawn: case M.Beacon: case M.Strike: case M.Wave: case M.Note: case M.Clock: case M.Drop: case M.DepotHp: case M.Heli: case M.Hook: case M.Ball: if (fromHost && fighting) FromHost(m); return true;
                case M.DepotHit: { int i = r.RShort(); var v = Car(); float d = r.RFloat(); if (host && fighting && May(v) && d > 0 && i < things.Count && things[i]) things[i].Hit(d, v, true); return true; }
            }
            return false;
        }
        void FromHost(M m)
        {
            var G = GameManager.I; var e = G.enc; if (!e) return; switch (m)
            {
                case M.Spawn: ReadSpawn(e); break;
                case M.Beacon: { var p = r.RV3(); var c = Tint(r); float t = r.RFloat(); e.StartCoroutine(e.Beacon(p, c, Mathf.Clamp(t, .1f, 5))); break; }
                case M.Strike: { var p = r.RV3(); float rad = r.RFloat(); e.StartCoroutine(e.Strike(p, Mathf.Clamp(rad, 1, 30), e.boss && e.boss.Ours ? 55 * e.boss.mods.damage : 1, e.boss ? e.boss : Rival())); break; }
                case M.Wave: if (e.boss) e.StartCoroutine(e.Shockwave()); break;
                case M.Note: { string s = Plain(r.RStr()); var c = Tint(r); HUD.Toast(s, c); break; }
                case M.Clock: { float t = r.RFloat(); int left = r.RShort(); bool crane = r.RBool(); e.timer = t; e.netLeft = left; if (crane) { float yaw = r.RFloat(), out1 = r.RFloat(); if (WreckingBall.I) WreckingBall.I.NetAim(yaw, out1); } break; }
                case M.Drop: { int k = Mathf.Min(r.RByte(), 4), g = Mathf.Min(r.RByte(), GameTuning.Guns - 1); var p = r.RV3(); var u = Pickup.Create((PickupKind)k, (WeaponId)g, p); u.transform.SetParent(G.arena.transform, true); pads.Add(u); break; }
                case M.DepotHp: { int i = r.RShort(); float hp = r.RFloat(); if (i < things.Count && things[i]) things[i].hp = hp; break; }
                case M.Heli: { var v = Car(); var t = Car(); var h = v ? v.GetComponent<Heli>() : null; if (h && t) h.NetShoot(t); break; }
                case M.Hook: { var v = Car(); var t = Car(); var h = v ? v.GetComponent<HarpoonGun>() : null; if (h && t) h.NetThrow(t); break; }
                case M.Ball: { var p = r.RV3(); var lane = r.RV3(); float floor = r.RFloat(); if (WreckingBall.I && lane.sqrMagnitude > .1f) WreckingBall.I.NetWarn(p, lane.normalized, floor); break; }
            }
        }
        /// <summary>Any living car of the gang, to put a shell to somebody's name: its owner's machine then does the damage, and nobody else's.</summary>
        static Vehicle Rival() { foreach (var v in GameManager.I.vehicles) if (v && v.Alive && !v.human && v.team != 0 && v.remote) return v; return null; }
        static string Plain(string s) { return s.Replace("<", "").Replace(">", ""); }

        // ---- told by the host. Each does nothing offline and on a guest's machine.
        static bool Tells { get { return Fight && I.host; } }
        /// <summary>A rival or boss has just been built here: give it a number and have everyone build the same one.</summary>
        public static void Spawned(Vehicle v, int heli, bool hook)
        {
            if (!Tells) return; var n = I; int id = -1; for (int i = 0; i < MaxCars - MaxPlayers && id < 0; i++) { int k = MaxPlayers + (n.nextCar + i) % (MaxCars - MaxPlayers); if (!n.cars[k]) id = k; } if (id < 0) for (int i = 0; i < MaxCars - MaxPlayers && id < 0; i++) { int k = MaxPlayers + (n.nextCar + i) % (MaxCars - MaxPlayers); if (!n.cars[k].Alive) id = k; } if (id < 0) return; n.nextCar = id - MaxPlayers + 1;
            v.netId = id; v.owner = 0; v.remote = false; n.cars[id] = v; var w = n.w; n.Begin(M.Spawn); w.Byte(id); int def = Array.IndexOf(GameTuning.I.vehicles, v.def); w.Byte(def < 0 ? 255 : def); Tint(w, v.color); w.V3(v.transform.position); w.Rot(v.transform.rotation); w.Str(v.driver); w.Float(v.maxHealth); w.Byte(v.team); w.SByte(v.kit); w.Byte((v.elite ? 1 : 0) | (v.hasGun ? 2 : 0) | (v.boss ? 4 : 0) | (hook ? 8 : 0)); w.Byte(heli); w.Byte((int)v.role); w.Str(v.affix); w.Float(v.worth);
            var m = v.mods; w.Half(m.damage); w.Half(m.speed); w.Half(m.accel); w.Half(m.taken); w.Half(m.trail); w.Half(m.burn); w.Half(m.recharge); int guns = 0; for (int i = 0; i < GameTuning.Guns; i++) if (v.level[i] > 0) guns |= 1 << i; w.Int(guns); w.SByte(v.current); n.All();
        }
        void ReadSpawn(Encounter e)
        {
            int id = r.RByte(), def = r.RByte(); var c = Tint(r); var p = r.RV3(); var q = r.RRot(); string name = Plain(r.RStr()); float hp = r.RFloat(); int team = r.RByte(), kit = r.RSByte(), f = r.RByte(), heli = r.RByte(), role = r.RByte(); string affix = Plain(r.RStr()); float worth = r.RFloat();
            var m = new Mods { damage = r.RHalf(), speed = r.RHalf(), accel = r.RHalf(), taken = r.RHalf(), trail = r.RHalf(), burn = r.RHalf(), recharge = r.RHalf() }; int guns = r.RInt(), now = r.RSByte(); if (id < MaxPlayers || id >= MaxCars || def != 255 && def >= GameTuning.I.vehicles.Length || hp <= 0) throw new FormatException("rival");
            var v = Vehicle.Spawn(def == 255 ? MechBoss.Def : GameTuning.I.vehicles[def], c, p, q, name, false, m, hp, team, def == 255 ? -1 : KitOf(def, kit)); v.elite = (f & 1) != 0; v.affix = affix; v.worth = worth; GameManager.I.vehicles.Add(v);
            if (def == 255) v.gameObject.AddComponent<MechWalker>().Setup(v); for (int i = 0; i < GameTuning.Guns; i++) if ((guns >> i & 1) == 1) v.Give(i, 1); v.Select(now); v.hasGun = (f & 2) != 0; if ((f & 4) != 0) { v.boss = true; e.boss = v; Encounter.WeakPoint(v); } if ((f & 8) != 0) HarpoonGun.Fit(v); if (heli > 0) Heli.Fit(v, Mathf.Min(heli, 2)); if (role <= (int)Role.Hauler) Crafty.Fit(v, (Role)role);
            v.netId = id; v.owner = 0; v.remote = true; cars[id] = v; v.car.Ghost(); v.car.Body.linearVelocity = heli > 0 ? Vector3.zero : Vector3.down * 12;
        }
        public static void Lit(Vector3 p, Color c, float t) { if (!Tells) return; I.Begin(M.Beacon); I.w.V3(p); Tint(I.w, c); I.w.Float(t); I.All(); }
        public static void Struck(Vector3 p, float rad) { if (!Tells) return; I.Begin(M.Strike); I.w.V3(p); I.w.Float(rad); I.All(); }
        public static void Waved() { if (!Tells) return; I.Begin(M.Wave); I.All(); }
        public static void Note(string s, Color c) { if (!Tells) return; I.Begin(M.Note); I.w.Str(s); Tint(I.w, c); I.All(); }
        public static void Dropped(Pickup u) { if (!Tells) return; I.pads.Add(u); I.Begin(M.Drop); I.w.Byte((int)u.kind); I.w.Byte((int)u.weapon); I.w.V3(u.transform.position); I.All(); }
        public static void HeliFire(Vehicle v, Vehicle t) { if (!Tells) return; I.Begin(M.Heli); I.Id(v); I.Id(t); I.All(); }
        public static void Hooked(Vehicle v, Vehicle t) { if (!Tells) return; I.Begin(M.Hook); I.Id(v); I.Id(t); I.All(); }
        public static void BallWarn(Vector3 spot, Vector3 lane, float floor) { if (!Tells) return; I.Begin(M.Ball); I.w.V3(spot); I.w.V3(lane); I.w.Float(floor); I.All(); }
        public void SendClear() { Begin(M.Clear); All(); }
        public void SendLost() { Begin(M.AllLost); All(); GameManager.I.RoadLost(); }
        /// <summary>Four times a second: the fight's clock, how many are left, and where the crane is pointing.</summary>
        void SendClock()
        {
            var e = GameManager.I.enc; if (!host || !e || (clock -= Time.unscaledDeltaTime) > 0) return; clock = .25f; Begin(M.Clock); w.Float(e.timer); w.Short(Mathf.Max(0, e.Rivals)); var b = WreckingBall.I; w.Bool(b); if (b) { w.Float(b.Yaw); w.Float(b.Trolley); } All();
        }

        // ---- told by whoever did it
        /// <summary>A depot is worn down by everybody, so the host keeps its armor.</summary>
        public static void DepotHit(Destructible d, float dmg, Vehicle who) { int i = I.things.IndexOf(d); if (i < 0) return; I.Begin(M.DepotHit); I.w.Short(i); I.Id(who); I.w.Float(dmg); I.All(); }
        public static void DepotHp(Destructible d) { if (!Tells) return; int i = I.things.IndexOf(d); if (i < 0) return; I.Begin(M.DepotHp); I.w.Short(i); I.w.Float(d.hp); I.All(); }
        /// <summary>A blast only its owner's machine knows about. kind: 0 predator missile, 1 the mech landing.</summary>
        public static void Boom(Vehicle v, Vector3 p, int kind) { if (!Fight || !v || !v.Ours) return; I.Begin(M.Boom); I.Id(v); I.w.V3(p); I.w.Byte(kind); I.All(); }
        void ReadBoom()
        {
            var v = Car(); var p = r.RV3(); int kind = r.RByte(); if (!v || v.Ours || !May(v)) return; if (kind == 0) { FX.Explosion(p, Predator.Radius, "explosion_big"); Explode.Damage(p, Predator.Radius, 1, 16, v, null, "Predator missile"); }
            else { FX.Explosion(p + Vector3.up * .5f, 5, "explosion"); FX.Dust(p, 30, 7); FX.Ring(p, 16, new Color(1, .6f, .3f, .8f), .45f); Explode.Damage(p + Vector3.up, 11, 1, 9, v, v, "Stomp"); } /* the push is real, the damage comes from its owner */
        }
        public static void LitOil(Vehicle v) { if (!Fight || !v.Ours) return; I.Begin(M.Oil); I.Id(v); I.All(); }
        /// <summary>A wait everyone works out alike, for dangers that run on their own clock: 5 to 11 seconds.</summary>
        public static float Steady(Vector3 p, int turn) { float x = Mathf.Sin(p.x * 12.9898f + p.z * 78.233f + turn * 37.719f) * 43758.5453f; return 5 + 6 * (x - Mathf.Floor(x)); }
    }

    public partial class GameManager
    {
        bool relay, onward; string fellTo; const float Revive = .3f;

        /// <summary>A living player for the rivals to go after: offline that is you.</summary>
        public Vehicle Prey()
        {
            if (!Net.Fight) return player && player.Alive ? player : null; /* online: people on the road, never the friends of the gang */ int n = 0; Vehicle pick = null; foreach (var v in vehicles) if (v && v.human && v.Alive && Random.Range(0, ++n) == 0) pick = v; return pick;
        }
        /// <summary>Everybody a person drives.</summary>
        public List<Vehicle> Humans() { var l = new List<Vehicle>(); foreach (var v in vehicles) if (v && (v.human || v.isPlayer && !Net.Villains)) l.Add(v); return l; }

        public void HostRoad() { if (Net.Hosting) Net.I.StartRoad(Mathf.Min(heat, MaxHeat), onlineGrit, Mathf.Max(0, onlineRule - 3)); }
        public void RoadBegin(int seed, int h)
        {
            KeepOwn(); StopAllCoroutines(); Pause(false); Clear(); match = matchTeams = false; myTeam = 0; relay = onward = false; Highlights.Reset(); Coop.Leave(); run = new RunState { seed = seed, car = Net.Crew ? Net.I.players[Net.Driver].car : car, paint = paint, heat = h, scrap = 25 }; run.weapons[Career.Starter(car)] = 1; PlayerPrefs.SetInt("lastCar", car); Loot.HeadStart(run); map = run.Map(); OpenMap();
        }
        /// <summary>The host picked a stop: everybody drives there.</summary>
        public void RoadEnter(int row, int col)
        {
            if (run == null || phase != Phase.Map || row >= RunState.Rows || col >= RunState.Cols) return; var n = map[row, col]; if (n == null || !CanEnter(n)) return; relay = true; try { Enter(n); } finally { relay = false; }
        }
        /// <summary>True when online play has taken over a step the solo run would do at once.</summary>
        bool RoadPick(MapNode n) { if (!Net.Road || relay) return false; if (phase != Phase.Map) return true; if (Net.Villains) { if (!Net.Foes) Net.I.HeroPicks(n.row, n.col); return true; } if (Net.Hosting) Net.I.PickNode(n.row, n.col); return true; }
        /// <summary>Host: the hero sits at another machine and picked a stop.</summary>
        public void RoadAsked(int row, int col) { if (run == null || phase != Phase.Map || row >= RunState.Rows || col >= RunState.Cols) return; var n = map[row, col]; if (n != null && CanEnter(n)) Net.I.PickNode(row, col); }
        bool RoadWait() { if (!Net.Road || onward) return false; bool bet = run.bet; Menu.I.WaitPage(); Net.I.Finished(bet); return true; }
        public void Onward(bool bet) { if (run == null) return; run.bet = bet; onward = true; try { Leave(); } finally { onward = false; } }
        /// <summary>Before a fight: tell the others what you drive and wait for theirs.</summary>
        bool RoadGear()
        {
            if (!Net.Road) return false; StopAllCoroutines(); Time.timeScale = 1; phase = Phase.Choice; HUD.Show(false); Menu.I.WaitPage();
            var g = new NetRig { slot = Net.Me, name = Net.MyName, car = run.car, kit = MyKit(run.car), paint = GameTuning.Paint(run.paint), hp = run.hp, flats = run.flats, panels = run.panels, ups = new List<string>(run.ups), bad = new List<string>(run.curses) }; Array.Copy(run.weapons, g.weapons, GameTuning.Guns); Net.I.Bring(g); return true;
        }

        /// <summary>Builds the fight on every machine alike. The arena comes from the road's seed, what is in it from the fight's.</summary>
        public void BuildRoad(NetFight f)
        {
            StopAllCoroutines(); paused = false; AudioListener.pause = false; Time.timeScale = 1; Time.fixedDeltaTime = .02f; Clear(); match = matchTeams = false; myTeam = 0; ending = false; lonely = 0; fellTo = null; roster.Clear(); phase = Phase.Intro; matchTime = 0; var T = GameTuning.I; var r = run.Rng(5); DropArena();
            for (int i = 0; i < 4; i++) { DropArena(); int sd = r.Next(1 << 20); Random.InitState(sd); SetArena(Arena.Generate(run.act, sd)); if (arena.nav.Reachable > 330) break; }
            Random.InitState(f.seed); Pickup.All.Clear(); arena.SpawnPickups(); arena.SpawnExtras(); Random.InitState(f.seed + 1); enc = Encounter.Create(this, node.type); Random.InitState(Environment.TickCount); Jumbotron.Build(arena);
            var at = arena.nav.Nearest(arena.playerStart); var look = Quaternion.LookRotation(new Vector3(-at.x, 0, -at.z) + Vector3.forward * .01f); var taken = new List<Vector3>(); Vector3[] spread = { Vector3.zero, new Vector3(5, 0, 0), new Vector3(-5, 0, 0), new Vector3(0, 0, -8), new Vector3(0, 0, 8), new Vector3(5, 0, -8), new Vector3(-5, 0, -8), new Vector3(10, 0, 0), new Vector3(-10, 0, 0), new Vector3(5, 0, 8), new Vector3(-5, 0, 8) };
            foreach (var g in f.rigs)
            {
                if (Net.Villains && g.slot != Net.HeroSlot) continue;
                var p = at; float best = -1; foreach (var o in spread) { var q = arena.nav.Nearest(at + look * o); float gap = 99; foreach (var t in taken) gap = Mathf.Min(gap, (t - q).magnitude); if (gap > best) { best = gap; p = q; } if (gap > 4.6f) break; } taken.Add(p);
                RoadCar(g, p + Vector3.up * .6f, look);
            }
            if (!player) player = vehicles[0]; cam.target = player; cam.Snap(); Menu.I.Hide(); HUD.Show(true); HUD.I.Bind(player); AudioMan.Music(node.type == NodeType.Boss ? (run.finale ? "music_finale" : "music_boss") : Song(run.act)); Highlights.Fight(arena); HUD.Title(enc.Title, "Waiting for everyone"); if (Net.Villains && player.isPlayer) HUD.Title("YOU ARE THE HERO", "Waiting for everyone"); if (Net.Foes) Gang.Fit(enc.gameObject, player);
        }

        /// <summary>One player's own car, with everything bolted on to it.</summary>
        Vehicle RoadCar(NetRig g, Vector3 p, Quaternion look)
        {
            var T = GameTuning.I; bool me = g.slot == Net.Me || Net.Crew; var s = new RunState { car = g.car, act = run.act, row = run.row, ups = g.ups, curses = g.bad }; float max = s.MaxHealth * Net.CrewArmor * Net.HeroArmor; if (Net.Crew) Net.I.KnowCrew(g.ups); var v = Vehicle.Spawn(T.vehicles[g.car], g.paint, p, look, me ? "YOU" : g.name, me, s.Build(), max, 0, g.kit); v.health = max * g.hp; v.RefreshPlates(); v.RestoreDamage(g.flats, g.panels);
                int sig = (int)v.def.weapon; if (g.weapons[sig] > 0) v.Give(sig, g.weapons[sig]); for (int i = 0; i < GameTuning.Guns; i++) if (i != sig && g.weapons[i] > 0) v.Give(i, g.weapons[i]); Net.I.Enlist(v, new CarSpec { id = g.slot, owner = g.slot, human = true }); Net.I.Dressed(v, g.slot); vehicles.Add(v); if (me) { player = v; if (v.Ours) v.gameObject.AddComponent<PlayerDriver>(); if (Net.Crew) CrewGuns.Fit(v); } return v;
        }

        /// <summary>Host only: the run ends when nobody is left driving.</summary>
        void RoadRules() { if (!Net.Hosting || !Net.Fight || ending || phase != Phase.Fight) return; Net.I.MindGang(); if (Net.Swapping) { lonely = 0; return; } foreach (var v in vehicles) if (v && v.human && v.Alive) { lonely = 0; return; } lonely += Time.deltaTime; if (lonely > 1) { ending = true; Net.I.SendLost(); } }
        public void RoadCleared() { if (phase == Phase.Intro) phase = Phase.Fight; Cleared(); }
        public void RoadLost() { StopAllCoroutines(); StartCoroutine(RoadEnd()); }
        IEnumerator RoadEnd() { phase = Phase.Over; HUD.Big(Net.Villains ? "THE MECH WINS" : "ALL WRECKED", 2.4f); AudioMan.UI("lose"); yield return new WaitForSeconds(2.9f); run.time += matchTime; if (Net.I) Net.I.FightOver(); if (Net.Villains) GangFinish(-1); else Finish(false, fellTo ?? "the gang"); }
    }

    public partial class Encounter
    {
        /// <summary>On a guest's machine: how many the host says are left.</summary>
        [NonSerialized] public int netLeft = -1; public int Rivals { get { return goal == Goal.LastCar ? (G.match ? G.HostilesAlive : G.EnemiesAlive + pending) : Left; } }
    }

    public partial class Heli
    {
        Vehicle mark;
        /// <summary>The same burst or missiles as on the host's machine. They only look and push here.</summary>
        public void NetShoot(Vehicle t) { if (!v || !v.Alive) return; mark = t; if (kind == 1) { burst = 1.6f; volley = 0; AudioMan.Play("rotary", Muzzle(1), .7f, .9f, 120); } else StartCoroutine(Volley(t)); }
        void Shadow(Rigidbody b, float dt) { v.car.NetFly(dt); vel = b.linearVelocity; if (burst <= 0) return; burst -= dt; volley -= dt; if (volley <= 0 && mark) { volley = .075f; Gatling(Muzzle(1), mark); } }
    }
    public partial class MechWalker { public void NetWalk() { speed = v.car.ForwardSpeed; yawRate = body.angularVelocity.y * Mathf.Rad2Deg; } }
    public partial class CarController { public void NetFly(float dt) { GhostStep(dt); } }
    public partial class Slick { public void NetPour(bool on) { if (on) tank = Mathf.Max(tank, .3f); Pouring = on; } }
    public partial class HarpoonGun { public void NetThrow(Vehicle t) { if (shot || !v || !v.Alive) return; var to = t.Center - turret.position; to.y = 0; if (to.sqrMagnitude > .1f) turret.rotation = Quaternion.LookRotation(to); tip.gameObject.SetActive(false); shot = Harpoon.Fire(this, t); } }
    public partial class WreckingBall
    {
        float netYaw, netOut; bool told; public float Yaw { get { return yaw; } } public float Trolley { get { return trolley; } }
        public void NetAim(float y, float o) { netYaw = y; netOut = o; told = true; }
        /// <summary>A guest's crane follows the host's until it warns, and never picks a car by itself.</summary>
        void NetRest(float dt) { if (told) { yaw = Mathf.MoveTowardsAngle(yaw, netYaw, 58 * dt); trolley = Mathf.MoveTowards(trolley, netOut, 26 * dt); } length = Mathf.MoveTowards(length, H - 14, 8 * dt); side = Mathf.MoveTowards(side, 0, 8 * dt); }
        public void NetWarn(Vector3 spot, Vector3 lane, float ground) { Aim(spot, 1e6f); Spot = spot; floor = ground; Lane = lane; side = 0; sway = Vector3.zero; lastPivot = Pivot; Go(S.Warn); Mark(); AudioMan.Play("horn", Spot, 1, 1, 150); var G = GameManager.I; if (G.player && (G.player.transform.position - Spot).magnitude < 34) HUD.Toast("WRECKING BALL", Kit.Red); }
    }

    public partial class Menu
    {
        /// <summary>You are done and somebody else is not.</summary>
        public bool Waiting { get { return waitPage && page == waitPage; } } RectTransform waitPage;
        public void WaitPage()
        {
            New(null, .8f); waitPage = page; SteelHeader(page, "WAITING FOR THE OTHERS", "You all drive on together."); RunStrip(); Follow(WaitPage); var bars = new UnityEngine.UI.Image[Net.MaxPlayers]; var names = new UnityEngine.UI.Text[Net.MaxPlayers];
            for (int i = 0; i < Net.MaxPlayers; i++) { float y = -240 - i * 74; bars[i] = Kit.Img(page, null, Color.white, Kit.TL, new Vector2(110, y), new Vector2(860, 66)); names[i] = Kit.Txt(page, "", 38, Kit.Paper, Kit.TL, new Vector2(136, y), new Vector2(810, 66), TextAnchor.MiddleLeft, true); }
            void Say() { if (!Net.On) return; var N = Net.I; for (int i = 0; i < Net.MaxPlayers; i++) { bool on = i < N.players.Count; bars[i].enabled = on; names[i].text = ""; if (!on) continue; var p = N.players[i]; bool ok = (N.Ready4 >> p.slot & 1) == 1 || p.slot == Net.Me; bars[i].color = ok ? new Color(.3f, .85f, .4f, .2f) : new Color(1, 1, 1, .07f); names[i].text = p.name + (ok ? "   <color=#6FE08A>READY</color>" : "   <color=#BDB4A4>STILL BUSY</color>"); } }
            Say(); page.gameObject.AddComponent<PageTick>().act = Say; Focus(Steel.Btn(page, "LEAVE", Kit.TL, new Vector2(110, -600), new Vector2(260, 78), G.ShowMenu));
        }
        /// <summary>Under the results of an online run.</summary>
        void RoadOver() { back = G.OnlineLobby; Focus(Steel.Btn(page, "LOBBY", Kit.TL, new Vector2(110, -540), new Vector2(430, 78), G.OnlineLobby, true)); Steel.Btn(page, "LEAVE", Kit.TL, new Vector2(110, -632), new Vector2(430, 78), G.ShowMenu); }
    }
}
