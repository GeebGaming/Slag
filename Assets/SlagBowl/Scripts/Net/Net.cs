using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>Somebody in an online game. Slot 0 is the host.</summary>
    public class NetPlayer { public int slot, car, kit, gun, flame, topper; public Color paint; public string name = "DRIVER"; public bool loaded; }
    /// <summary>One car at the start of an online fight, worked out by the host so everyone builds the same thing.</summary>
    public class CarSpec { public int id, owner, car, kit, gun, team, style; public bool human; public Color paint; public string name; public float hp, damage, recharge, yaw; public Vector3 at; }
    /// <summary>An online fight as the host announces it.</summary>
    public class NetFight { public NetRules rules; public int seed, arena, skill; public bool teams, road; public List<NetRig> rigs = new List<NetRig>(); public List<int> exotics = new List<int>(); public List<CarSpec> cars = new List<CarSpec>(); }

    /// <summary>
    /// Online play. One player hosts, up to three join, everything passes through the host.
    /// Every car belongs to exactly one machine: yours to you, the computer's cars to the host. Its owner drives it and decides what hurts it; everyone else shows a ghost
    /// that follows the owner's reports (NetGhost.cs). Shots are played out on every machine, but only the shooter's machine reports hits, and only the owner of the car that
    /// was hit takes the armor off. That one rule in Vehicle.Damage covers every weapon.
    /// </summary>
    public partial class Net : MonoBehaviour
    {
        public const int Version = 6, MaxPlayers = 4, MaxCars = 32; public const ushort Port = 27515; const float Rate = 30;
        enum M : byte { Hello = 1, Welcome, Full, Lobby, Start, Loaded, Go, End, Ping, Pong, State, Hit, Hurt, Dead, Fire, StopFire, MineDrop, MineBoom, Took, Pop, Gone,
            /* the co-op run (NetRoad.cs) */ Road, Node, Ready, Who, Onward, Rig, Brawl, Clear, AllLost, Spawn, Beacon, Strike, Wave, Note, Clock, Drop, DepotHit, DepotHp, Heli, Hook, Ball, Boom, Oil,
            /* the shared car (NetCrew.cs) */ Seats, SeatAsk, Aim, GunHit, Swap, Gauges,
            /* friends as the gang (NetVillain.cs) */ Give, Back, Want, Trap, Shell, VentUp, NoCar, Heir, PickAsk, Swing,
            /* match rules (NetRules.cs) */ Return }

        public static Net I;
        /// <summary>In an online session, in the lobby or in a fight.</summary>
        public static bool On { get { return I && I.link != null; } }
        /// <summary>In an online fight.</summary>
        public static bool Fight { get { return On && I.fighting; } }
        public static bool Hosting { get { return On && I.host; } }
        public static int Me { get { return I ? I.slot : 0; } }
        public readonly List<NetPlayer> players = new List<NetPlayer>(); public string status = ""; public float rtt; public NetFight fight; public Action changed; public static List<int> Exotics = new List<int>();
        INetLink link; bool host, fighting, joined, going; /* what the host has set up in the lobby */ [NonSerialized] public int arena, rule, skill, roadHeat; public bool Joined { get { return joined; } } int slot; readonly Dictionary<int, int> slotOf = new Dictionary<int, int>(); /* the host's peers and their slots */ readonly Vehicle[] cars = new Vehicle[MaxCars];
        readonly NetBuf w = new NetBuf(), r = new NetBuf(); readonly Dictionary<int, NetBuf> outbox = new Dictionary<int, NetBuf>();

        // ---- numbers a test can read
        public static int Hits, Hurts, BadMessages; public static long BytesOut, BytesIn; public Vehicle Car(int id) { return id >= 0 && id < MaxCars ? cars[id] : null; }

        // ---- the shared clock: everyone counts in the host's time, so a report says when it was true and not when it arrived
        double offset, pingAt, bestRtt = 9; double bestAt; public static double Now { get { return Time.realtimeSinceStartupAsDouble + (I ? I.offset : 0); } }

        // ---- opening and closing
        static Net Make(INetLink l, bool host)
        {
            Leave(); var n = I = new GameObject("Net").AddComponent<Net>(); DontDestroyOnLoad(n.gameObject); n.link = l; n.host = host; l.Joined = n.PeerIn; l.Left = n.PeerOut; l.Got = n.Got; return n;
        }
        public static Net Host(INetLink l) { var n = Make(l, true); var me = Self(); me.slot = 0; n.players.Add(me); n.joined = true; n.status = l.Failed ?? ""; var G = GameManager.I; G.onlineRule = Mathf.Clamp(PlayerPrefs.GetInt("netrule", 3), 0, Menu.OnlineModes.Length - 1); G.onlineGrit = Mathf.Clamp(PlayerPrefs.GetInt("netgrit", 1), 0, 2); return n; }
        public static Net Join(INetLink l) { var n = Make(l, false); n.slot = -1; n.status = "Connecting..."; return n; }
        public static void Leave()
        {
            if (!I) return; var n = I; I = null; n.fighting = false; if (n.link != null) { if (n.host) foreach (var p in n.slotOf.Keys) n.link.Send(p, new[] { (byte)1, (byte)0, (byte)M.Gone }, 3, true); try { n.link.Flush(); n.link.Close(); } catch (Exception e) { Debug.LogWarning("Net close: " + e.Message); } n.link = null; } Destroy(n.gameObject);
        }
        void OnDestroy() { if (link != null) { link.Close(); link = null; } }

        /// <summary>The name shown to others.</summary>
        public static string MyName { get { var s = PlayerPrefs.GetString("netname", ""); return s != "" ? s : "DRIVER " + (100 + Mathf.Abs(SystemInfo.deviceUniqueIdentifier.GetHashCode()) % 900); } set { PlayerPrefs.SetString("netname", Tidy(value)); PlayerPrefs.Save(); } }
        /// <summary>A name somebody else sent goes on screen, so it is short and can't carry text styling.</summary>
        static string Tidy(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if (b.Length < 16 && (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.')) b.Append(c); var t = b.ToString().Trim().ToUpper(); return t == "" ? "DRIVER" : t; }
        static NetPlayer Self() { var G = GameManager.I; int c = G.OwnCar, q = c == G.car ? G.paint : PlayerPrefs.GetInt("paint" + c, GameTuning.StartPaint(c)); return new NetPlayer { name = MyName, car = c, paint = GameTuning.Paint(q), kit = GameManager.MyKit(c), gun = Career.Starter(c), flame = Loot.Fitted(LootKind.Flame), topper = Loot.Fitted(LootKind.Topper) }; }
        /// <summary>Tells the others you changed your car in the lobby.</summary>
        public void Changed()
        {
            var me = Self(); me.slot = slot; if (!joined) return; for (int i = 0; i < players.Count; i++) if (players[i].slot == slot) players[i] = me; if (host) SendLobby(); else { Begin(M.Hello); w.Int(Version); Put(w, me); All(); }
        }
        static void Put(NetBuf b, NetPlayer p) { b.Byte(p.slot); b.Str(p.name); b.Byte(p.car); b.SByte(p.kit); b.Byte(p.gun); b.Byte(p.flame); b.Byte(p.topper); Tint(b, p.paint); }
        static NetPlayer Take(NetBuf b) { var p = new NetPlayer { slot = b.RByte(), name = Tidy(b.RStr()), car = Mathf.Min(b.RByte(), GameTuning.I.vehicles.Length - 1), kit = b.RSByte(), gun = Mathf.Min(b.RByte(), GameTuning.Guns - 1), flame = Piece(LootKind.Flame, b.RByte()), topper = Piece(LootKind.Topper, b.RByte()), paint = Tint(b) }; p.kit = KitOf(p.car, p.kit); return p; }
        static int Piece(LootKind k, int id) { return Loot.Find(k, id) != null ? id : 0; }
        static int KitOf(int car, int kit) { return kit >= 0 && car < PackModel.Kit.Length ? PackModel.Kit[car] : -1; }
        static void Tint(NetBuf b, Color c) { Color32 q = c; b.Byte(q.r); b.Byte(q.g); b.Byte(q.b); }
        static Color Tint(NetBuf b) { return new Color32((byte)b.RByte(), (byte)b.RByte(), (byte)b.RByte(), 255); }

        // ---- sending. Sure messages are gathered and go out together once a frame, in order.
        void Begin(M m) { w.Clear(); w.Byte((int)m); }
        void To(int peer) { if (!outbox.TryGetValue(peer, out var o)) outbox[peer] = o = new NetBuf(); Append(o, w.a, w.n); }
        static void Append(NetBuf o, byte[] d, int n) { o.Short(n); for (int i = 0; i < n; i++) o.Byte(d[i]); }
        /// <summary>To everybody: the host to all guests, a guest to the host, who passes it on.</summary>
        void All() { if (!host) { To(0); return; } foreach (var kv in slotOf) To(kv.Key); }
        void SendOut() { foreach (var kv in outbox) { if (kv.Value.n == 0) continue; BytesOut += kv.Value.n; link.Send(kv.Key, kv.Value.a, kv.Value.n, true); kv.Value.Clear(); } link.Flush(); }

        // ---- people coming and going
        void PeerIn(int peer) { if (host) return; status = "Joining..."; Begin(M.Hello); w.Int(Version); Put(w, Self()); To(peer); }
        void PeerOut(int peer)
        {
            if (!host) { Lost("The host left the game."); return; } if (!slotOf.TryGetValue(peer, out int s)) return; slotOf.Remove(peer); outbox.Remove(peer); var p = players.Find(x => x.slot == s); players.RemoveAll(x => x.slot == s); if (p != null && fighting) HUD.Toast(p.name + " LEFT", Kit.Amber); SendLobby();
            if (!fighting) { Quit(s); return; } if (!Villains) GameManager.I.Gone(s); foreach (var v in cars) if (v && v.owner == s) { if (Villains && !v.human) { TakeBack(v); continue; } v.owner = 0; v.remote = false; if (v.Alive) v.SelfDestruct(); } HeirLeft(s); Ready();
        }
        void Quit(int s) { done.Remove(s); rigs.Remove(s); HeirLeft(s); if (road) Barrier(); }
        /// <summary>The session is over for this player, for a reason worth reading.</summary>
        void Lost(string why) { Leave(); var G = GameManager.I; if (!G) return; Debug.Log("NET lost: " + why); G.ShowMenu(); Menu.I.OnlinePage(why); }
        public void SendLobby() { changed?.Invoke(); if (!host) return; var G = GameManager.I; Begin(M.Lobby); w.Byte(G.matchArena); w.Byte(G.onlineRule); w.Byte(G.onlineGrit); w.Byte(Mathf.Min(G.heat, GameManager.MaxHeat)); G.netRules.Write(w); w.Byte(G.matchSkill); w.Byte(players.Count); foreach (var p in players) Put(w, p); All(); }

        // ---- receiving
        void Got(int peer, byte[] d, int n)
        {
            heard = Time.unscaledTime; BytesIn += n; int at = 0; while (at + 2 <= n) { int len = d[at] | d[at + 1] << 8; at += 2; if (len == 0 || at + len > n) { BadMessages++; return; } r.Load(d, at, len); at += len; try { Handle(peer); } catch (FormatException e) { BadMessages++; Debug.LogWarning("Net: dropped a bad message: " + e.Message); } if (link == null) return; }
        }
        int from; bool fromHost; float heard, fret;
        void Handle(int peer)
        {
            var m = (M)r.RByte(); if (host) { if (!slotOf.TryGetValue(peer, out from)) from = -1; } else from = 0; fromHost = !host;
            if (host && from < 0 && m != M.Hello) return; // strangers may only introduce themselves
            switch (m)
            {
                case M.Hello: if (host) Hello(peer); break;
                case M.Ping: { double t = r.RDouble(); if (!host) break; Begin(M.Pong); w.Double(t); w.Double(Time.realtimeSinceStartupAsDouble); To(peer); break; }
                case M.Pong: if (!host) Pong(r.RDouble(), r.RDouble()); break;
                case M.Loaded: if (!host) break; foreach (var p in players) if (p.slot == from) p.loaded = true; Ready(); break;
                case M.Full: if (fromHost) Lost(r.RStr()); break;
                case M.Gone: if (fromHost) Lost("The host closed the game."); break;
                case M.Welcome: if (!fromHost) break; slot = r.RByte(); joined = true; status = ""; changed?.Invoke(); break;
                case M.Lobby: { if (!fromHost) break; arena = Mathf.Clamp(r.RByte(), 0, 4); rule = Mathf.Clamp(r.RByte(), 0, Menu.OnlineModes.Length - 1); int hard = Mathf.Clamp(r.RByte(), 0, 2); if (!road) grit = hard; roadHeat = r.RByte(); set = NetRules.Read(r); skill = Mathf.Clamp(r.RByte(), 0, 2); int n = Mathf.Min(r.RByte(), MaxPlayers); players.Clear(); for (int i = 0; i < n; i++) players.Add(Take(r)); changed?.Invoke(); break; }
                case M.Start: if (fromHost && joined) ReadStart(); break;
                case M.Go: if (fromHost && fighting) GameManager.I.OnlineGo(); break;
                case M.End: if (fromHost && fighting) GameManager.I.OnlineEnd(r.RByte()); break;
                default: if (OnRoad(m) || !fighting || OnGang(m)) break; if (host) Relay(peer, m == M.State || m == M.Aim); if (!OnCrew(m)) InFight(m); break;
            }
        }
        void Hello(int peer)
        {
            int ver = r.RInt(); var p = Take(r); if (slotOf.TryGetValue(peer, out int had)) { p.slot = had; for (int i = 0; i < players.Count; i++) if (players[i].slot == had) { p.loaded = players[i].loaded; players[i] = p; } SendLobby(); return; }
            string no = ver != Version ? "The host has a different version of the game." : players.Count >= MaxPlayers ? "That game is full." : fighting || road ? "That game has already started. Try again when it is over." : null; if (no != null) { Begin(M.Full); w.Str(no); To(peer); return; }
            int s = 1; while (players.Exists(x => x.slot == s)) s++; p.slot = s; slotOf[peer] = s; players.Add(p); Begin(M.Welcome); w.Byte(s); To(peer); SendLobby();
        }
        void Pong(double sent, double hostTime)
        {
            double now = Time.realtimeSinceStartupAsDouble, trip = now - sent; rtt = rtt == 0 ? (float)trip : Mathf.Lerp(rtt, (float)trip, .2f);
            if (trip <= bestRtt || now - bestAt > 10) { double want = hostTime + trip / 2 - now; offset = want; bestRtt = trip; bestAt = now; } // the quickest answer is the most honest one
        }
        /// <summary>The host passes a guest's report on to the other guests as it is.</summary>
        void Relay(int peer, bool quick)
        {
            foreach (var kv in slotOf) { if (kv.Key == peer) continue; if (!quick) { if (!outbox.TryGetValue(kv.Key, out var o)) outbox[kv.Key] = o = new NetBuf(); Append(o, r.a, r.n); } else { pack.Clear(); Append(pack, r.a, r.n); BytesOut += pack.n; link.Send(kv.Key, pack.a, pack.n, false); } }
        }
        readonly NetBuf pack = new NetBuf();

        // ---- starting a fight
        /// <summary>The host announces the fight; everyone, the host too, builds it from the same description.</summary>
        public void StartFight(NetFight f)
        {
            if (!host) return; fight = f; foreach (var p in players) p.loaded = false; going = false; Begin(M.Start); w.Int(f.seed); w.Byte(f.arena); w.Byte(f.skill); w.Bool(f.teams); (f.rules ?? GameManager.I.netRules).Write(w); w.Byte(f.exotics.Count); foreach (int e in f.exotics) w.Byte(e); w.Byte(f.cars.Count);
            foreach (var c in f.cars) Spec(w, c); All(); SendOut(); Load();
        }
        void ReadStart()
        {
            var f = new NetFight { seed = r.RInt(), arena = Mathf.Clamp(r.RByte(), 0, 4), skill = Mathf.Clamp(r.RByte(), 0, 2), teams = r.RBool(), rules = NetRules.Read(r) }; int n = r.RByte(); for (int i = 0; i < n; i++) f.exotics.Add(Mathf.Min(r.RByte(), GameTuning.Guns - 1)); n = r.RByte(); if (n > MaxCars) throw new FormatException("too many cars");
            for (int i = 0; i < n; i++) f.cars.Add(Spec(r));
            fight = f; Load();
        }
        void Load()
        {
            fighting = true; Array.Clear(cars, 0, MaxCars); laid.Clear(); mineNo = 0; Exotics = fight.exotics; nextCar = 0; clock = 0; GangFresh(); if (fight.road) GameManager.I.BuildRoad(fight); else GameManager.I.BuildOnline(fight); pads.Clear(); pads.AddRange(Pickup.All); things.Clear(); things.AddRange(GameManager.I.arena.GetComponentsInChildren<Destructible>(true)); Debug.Log("NET arena check " + Check());
            if (Arcade) StartCoroutine(Warm(fight)); else Built();
        }
        void Built() { if (host) { players.Find(p => p.slot == 0).loaded = true; Ready(); } else { Begin(M.Loaded); All(); } }
        /// <summary>One number for the whole layout: the same on every machine, or they are not playing in the same arena.</summary>
        public string Check()
        {
            unchecked { int h = 17; void Add(Vector3 p) { h = h * 31 + Mathf.RoundToInt(p.x * 10); h = h * 31 + Mathf.RoundToInt(p.y * 10); h = h * 31 + Mathf.RoundToInt(p.z * 10); } int c = 0; foreach (var col in GameManager.I.arena.GetComponentsInChildren<Collider>()) { Add(col.transform.position); c++; } foreach (var p in pads) { Add(p.transform.position); h = h * 31 + (int)p.kind * 20 + (int)p.weapon; } return h.ToString("X8") + " colliders " + c + " pads " + pads.Count + " breakables " + things.Count; }
        }
        void Ready() { if (!host || !fighting || going || players.Exists(p => !p.loaded)) return; going = true; Begin(M.Go); All(); GameManager.I.OnlineGo(); }
        public void Enlist(Vehicle v, CarSpec c) { v.netId = c.id; v.owner = c.owner; v.human = c.human; v.remote = c.owner != slot; cars[c.id] = v; if (v.remote) v.car.Ghost(); }
        /// <summary>Back in the lobby. The connection stays.</summary>
        public void FightOver() { fighting = false; if (GameManager.I && GameManager.I.run != null) crewHp = GameManager.I.run.hp; }
        public void SendEnd(int team) { Begin(M.End); w.Byte(team); All(); GameManager.I.OnlineEnd(team); }

        // ---- during a fight
        readonly List<Pickup> pads = new List<Pickup>(); readonly List<Destructible> things = new List<Destructible>(); readonly Dictionary<int, Mine> laid = new Dictionary<int, Mine>(); int mineNo; float tick, pingT;
        void Id(Vehicle v) { w.Byte(v ? v.netId : 255); }
        Vehicle Car() { int i = r.RByte(); return i < MaxCars ? cars[i] : null; }
        /// <summary>A guest may only speak for its own cars. What comes from the host is taken as it is: it has already checked.</summary>
        bool May(Vehicle v) { return !host || v && v.owner == from; }

        void Update()
        {
            if (link == null) return; link.Poll(); if (link == null) return; if (link.Failed != null) { if (!host) { Lost(link.Failed); return; } status = link.Failed; }
            if (!host && joined && (pingT -= Time.unscaledDeltaTime) <= 0) { pingT = bestAt == 0 || rtt == 0 ? .15f : .5f; Begin(M.Ping); w.Double(Time.realtimeSinceStartupAsDouble); To(0); }
            if (fighting && (tick -= Time.unscaledDeltaTime) <= 0) { tick = Mathf.Max(0, tick + 1 / Rate); SendState(); } if (fighting) SendClock();
            if (fighting && !host && Time.unscaledTime - heard > 2.5f && Time.unscaledTime > fret) { fret = Time.unscaledTime + 3; HUD.Toast("LOST TOUCH WITH THE HOST", Kit.Amber); }
        }
        void LateUpdate() { if (link != null) SendOut(); }

        void SendState()
        {
            int n = 0; foreach (var v in cars) if (v && v.Ours && v.Alive) n++; if (n == 0) return; int done = 0; foreach (var v in cars)
            {   // twelve cars to a message, so one never has to be cut in two on the way
                if (!v || !v.Ours || !v.Alive) continue; if (done % 12 == 0) { if (done > 0) Quick(); Begin(M.State); w.Double(Now); w.Byte(Mathf.Min(12, n - done)); } v.WriteState(w); done++;
            }
            Quick();
        }
        void Quick() { pack.Clear(); Append(pack, w.a, w.n); if (!host) { BytesOut += pack.n; link.Send(0, pack.a, pack.n, false); return; } foreach (var kv in slotOf) { BytesOut += pack.n; link.Send(kv.Key, pack.a, pack.n, false); } }

        void InFight(M m)
        {
            switch (m)
            {
                case M.State: { double t = r.RDouble(); int n = r.RByte(); for (int i = 0; i < n; i++) { var v = Car(); Vehicle.ReadState(r, v && v.remote && May(v) ? v : null, t, this); } break; }
                case M.Hit: { var v = Car(); var by = Car(); float d = r.RFloat(); var p = r.RV3(); string src = r.RStr(); bool fb = r.RBool(); if (!v || !by || !v.Ours || by.Ours || !May(by) || d < 0) break; Hits++; v.NetHit(d, by, p, src, fb); break; }
                case M.Hurt: { var v = Car(); var by = Car(); float d = r.RFloat(), hp = r.RFloat(), bar = r.RFloat(); var p = r.RV3(); string src = r.RStr(); int f = r.RByte(); if (!v || v.Ours || !May(v)) break; Hurts++; Tally(v, by, d, src); v.NetHurt(by, d, hp, bar, p, src, (f & 1) != 0, (f & 2) != 0); break; }
                case M.Dead: { var v = Car(); var by = Car(); float before = r.RFloat(); string src = r.RStr(); if (!v || v.Ours || !May(v)) break; v.NetDead(by, before, src); break; }
                case M.Fire: { var v = Car(); int g = r.RByte(); bool man = r.RBool(); var aim = r.RV3(); var t = Car(); if (!v || v.Ours || !May(v) || g >= GameTuning.Guns) break; v.NetFire(g, man, aim, t); break; }
                case M.StopFire: { var v = Car(); if (v && !v.Ours && May(v)) v.NetStop(); break; }
                case M.MineDrop: { var v = Car(); int no = r.RInt(); var p = r.RV3(); if (!v || v.Ours || !May(v)) break; Mine.Drop(v, p, no); break; }
                case M.MineBoom: { int no = r.RInt(); if (laid.TryGetValue(no, out var mine) && mine && (!host || no >> 16 == from)) mine.Blow(); laid.Remove(no); break; }
                case M.Took: { int i = r.RShort(); var v = Car(); if (i < pads.Count && pads[i] && May(v)) pads[i].Emptied(v); break; }
                case M.Pop: { int i = r.RShort(); var v = Car(); if (i < things.Count && things[i]) things[i].NetPop(v); break; }
                case M.Boom: ReadBoom(); break;
                case M.Return: Returned(); break;
                case M.Oil: { var v = Car(); if (v && !v.Ours && May(v) && v.slick) v.slick.Spark(); break; }
            }
        }

        // ---- what the game tells the others
        public static void Hit(Vehicle v, float dmg, Vehicle by, Vector3 p, string src, bool feedback) { var n = I; n.Begin(M.Hit); n.Id(v); n.Id(by); n.w.Float(dmg); n.w.V3(p); n.w.Str(src); n.w.Bool(feedback); n.All(); }
        public static void Hurt(Vehicle v, Vehicle by, float took, Vector3 p, string src, bool blocked, bool crit) { if (!Fight || !v.Ours) return; var n = I; n.Tally(v, by, took, src); n.Begin(M.Hurt); n.Id(v); n.Id(by); n.w.Float(took); n.w.Float(v.health); n.w.Float(v.barrier); n.w.V3(p); n.w.Str(src); n.w.Byte((blocked ? 1 : 0) | (crit ? 2 : 0)); n.All(); }
        public static void Dead(Vehicle v, Vehicle by, float before, string src) { if (!Fight || !v.Ours) return; var n = I; n.Begin(M.Dead); n.Id(v); n.Id(by); n.w.Float(before); n.w.Str(src); n.All(); }
        public static void Fired(Vehicle v, int gun) { if (!Fight || !v.Ours) return; var n = I; n.Begin(M.Fire); n.Id(v); n.w.Byte(gun); n.w.Bool(v.manned); n.w.V3(v.manned ? v.aimHit : v.aimPoint ?? Vector3.zero); n.Id(v.manned ? v.lockOn : v.RoofTarget); n.All(); }
        public static void Stopped(Vehicle v) { if (!Fight || !v.Ours) return; I.Begin(M.StopFire); I.Id(v); I.All(); }
        public static int MineOut(Vehicle v, Vector3 p) { if (!Fight || !v.Ours) return -1; int no = Me << 16 | I.mineNo++ & 0xFFFF; I.Begin(M.MineDrop); I.Id(v); I.w.Int(no); I.w.V3(p); I.All(); return no; }
        public static void MineKnown(int no, Mine m) { if (I && no >= 0) I.laid[no] = m; }
        /// <summary>The machine that dropped a mine decides when it goes off.</summary>
        public static bool MineOurs(int no) { return !Fight || no < 0 || no >> 16 == Me; }
        public static void MineGone(int no) { if (!Fight || no < 0 || no >> 16 != Me) return; I.Begin(M.MineBoom); I.w.Int(no); I.All(); I.laid.Remove(no); }
        public static void Took(Pickup p, Vehicle v) { if (!Fight) return; int i = I.pads.IndexOf(p); if (i < 0) return; I.Begin(M.Took); I.w.Short(i); I.Id(v); I.All(); }
        /// <summary>Set while a break somebody else reported is being shown, so it isn't reported again.</summary>
        public static bool Quiet;
        public static void Popped(Destructible d, Vehicle by) { if (!Fight || Quiet) return; int i = I.things.IndexOf(d); if (i < 0) return; I.Begin(M.Pop); I.w.Short(i); I.Id(by); I.All(); }
        /// <summary>What is still standing, for comparing two machines in a test.</summary>
        public string World() { int t = 0, p = 0; foreach (var d in things) if (d) t++; foreach (var q in pads) if (q && q.Ready) p++; return "breakables " + t + " pads " + p; }
    }
}
