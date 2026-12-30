using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace SlagBowl
{
    public partial class GameManager : MonoBehaviour
    {
        public enum Phase { Menu, Map, Intro, Fight, Cleared, Choice, Over }
        public static GameManager I;
        public Phase phase; public bool Fighting { get { return phase == Phase.Fight; } }
        /// <summary>Cars may hurt each other: a real fight, or the derby behind the main menu.</summary>
        public bool Live { get { return phase == Phase.Fight || attract && phase == Phase.Menu; } } [NonSerialized] public bool attract;
        public Arena arena; public Encounter enc; public readonly List<Vehicle> vehicles = new List<Vehicle>(); public Vehicle player; public ChaseCamera cam;
        public RunState run; public MapNode[,] map; public MapNode node; public int car, paint, heat, chromeEarned; public bool paused; public float matchTime; GameObject stageCar; Exhaust stageJet;

        // Chrome is the currency that survives a run. It unlocks cars.
        public static int Chrome { get { return PlayerPrefs.GetInt("chrome", 0); } set { PlayerPrefs.SetInt("chrome", value); } }
        public static int MaxHeat { get { return PlayerPrefs.GetInt("maxheat", 0); } }
        public static bool Unlocked(int i) { var d = GameTuning.I.vehicles[i]; return d.earn != "" ? Career.Get(d.earn) > 0 : d.unlockCost == 0 || PlayerPrefs.GetInt("car" + i, 0) == 1; }
        public static bool Buy(int i) { int c = GameTuning.I.vehicles[i].unlockCost; if (Chrome < c || GameTuning.I.vehicles[i].earn != "") return false; Chrome -= c; PlayerPrefs.SetInt("car" + i, 1); PlayerPrefs.Save(); return true; }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this; Application.targetFrameRate = -1; Perf.Setup(); Layers.Setup(); Random.InitState(Environment.TickCount);
            var c = new GameObject("Main Camera") { tag = "MainCamera" }; var cc = c.AddComponent<Camera>(); cc.nearClipPlane = .2f; cc.farClipPlane = 1700; c.AddComponent<AudioListener>(); cam = c.AddComponent<ChaseCamera>();
            var data = cc.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = Perf.Low ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (UniversalRenderPipeline.asset) UniversalRenderPipeline.asset.shadowDistance = Perf.Low ? 55 : 160; Quality.Create();
            Post(); FX.Create(); AudioMan.Create(); SlowMo.Create(); Haptics.Create(); Sight.Create(); Standout.Create(); Mirror.Create(); HUD.Create(); Menu.Create(); TouchControls.Create(); Highlights.Create(); Jumbotron.Create();
            car = PlayerPrefs.GetInt("lastCar", 0); if (!Unlocked(car)) car = 0; paint = PlayerPrefs.GetInt("paint" + car, GameTuning.StartPaint(car));
        }
        void Start() { if (!SlagBowl.Intro.Seen) SlagBowl.Intro.Play(ShowMenu); else ShowMenu(); } // the opening cutscene plays once, on first launch

        Volume post;
        void Post() { post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.priority = 10; }
        /// <summary>Swaps in an arena built elsewhere (the intro cutscene builds its own).</summary>
        public void UseArena(Arena a) { DropArena(); SetArena(a); }
        void SetArena(Arena a) { arena = a; if (!post) return; if (post.sharedProfile) Destroy(post.sharedProfile); post.sharedProfile = a.rig.Grade(); if (!SlagBowl.Intro.Live && !a.GetComponent<Atmosphere>()) a.gameObject.AddComponent<Atmosphere>(); /* the cutscenes stage their own */ }

        // ---- flow
        public void ShowMenu()
        {
            if (!keepNet) Net.Leave(); keepNet = false; myTeam = 0; StopAllCoroutines(); Pause(false); phase = Phase.Menu; run = null; match = false; Clear(); if (arena == null || arena.id != 0 || arena.stage == Vector3.zero) { DropArena(); SetArena(Arena.Build(0)); } cam.target = null; HUD.Show(false); AudioMan.Music("music_menu"); ShowCar(); Menu.I.Main();
        }
        int ownCar;
        /// <summary>The car shown in the garage, or the last one of yours while you look at one you have not unlocked.</summary>
        public int OwnCar { get { if (Unlocked(car)) ownCar = car; return Unlocked(ownCar) ? ownCar : 0; } }
        /// <summary>Drops a locked car you were only looking at.</summary>
        public void KeepOwn() { int c = OwnCar; if (c == car) return; car = c; paint = PlayerPrefs.GetInt("paint" + c, GameTuning.StartPaint(c)); }
        public void ShowCar()
        {
            if (Net.On) Net.I.Changed();
            if (stageCar) Destroy(stageCar); if (phase != Phase.Menu) return; var d = GameTuning.I.vehicles[car]; stageCar = new GameObject("Showroom"); stageCar.transform.position = arena.stage;
            var m = PackModel.Mat(d.hullHex, GameTuning.Paint(Loot.Try != null && Loot.Try.kind == LootKind.Paint ? Loot.Try.id : paint)); var spin = new GameObject("Spin").transform; spin.SetParent(stageCar.transform, false); spin.localPosition = Vector3.up * .5f; spin.localRotation = Quaternion.Euler(0, 205, 0);
            var rig = PackModel.BuildVehicle(d, spin, m, MyKit(car)); Loot.Dress(rig); stageJet = new Exhaust(rig, true); PackModel.BuildWeapon((WeaponId)Career.Starter(car), rig.socket, m);
            Geo.Obj("Disc", Geo.Cylinder(5, .5f, 48), Assets.Surface("metal", new Color(.3f, .32f, .35f), .5f, .4f), stageCar.transform, Vector3.up * .25f, Quaternion.identity); Geo.Obj("Rim", Geo.Cylinder(5.12f, .3f, 48), Assets.Surface("", new Color(1, .3f, .06f), 0, 0, .9f), stageCar.transform, Vector3.up * .2f, Quaternion.identity); Showroom.Dress(stageCar.transform, spin, car);
        }
        void DropArena() { if (arena) DestroyImmediate(arena.gameObject); arena = null; }
        public void Clear()
        {
            foreach (var v in vehicles) if (v) Destroy(v.gameObject); vehicles.Clear(); player = null; if (enc) Destroy(enc.gameObject); enc = null; ScrapBit.Vacuum = false; foreach (var b in ScrapBit.All.ToArray()) Destroy(b.gameObject); if (stageCar) Destroy(stageCar);
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(p.gameObject); foreach (var p in FindObjectsByType<FirePatch>(FindObjectsSortMode.None)) Destroy(p.gameObject); foreach (var s in Slick.All.ToArray()) Destroy(s.gameObject); foreach (var m in Mine.All.ToArray()) Destroy(m.gameObject); FX.Clear();
        }

        public void NewRun(int seed, bool daily)
        {
            match = false; Highlights.Reset(); if (!Coop.Starting) Coop.Leave(); run = new RunState { seed = seed, car = car, paint = paint, heat = heat, daily = daily, scrap = 25 }; run.weapons[daily ? (int)GameTuning.I.vehicles[car].weapon : Career.Starter(car)] = 1; PlayerPrefs.SetInt("lastCar", car); if (!daily && !Coop.Starting) Loot.HeadStart(run); map = run.Map(); OpenMap();
        }
        /// <summary>Couch co-op run in the SWAT van for everyone who joined.</summary>
        public void NewCoopRun() { car = 5; paint = 0; Coop.Starting = true; NewRun(UnityEngine.Random.Range(1, 99999999), false); Coop.Starting = false; run.coop = Coop.Players.Count; run.scrap = 25 + 10 * (run.coop - 1); }
        public void Continue() { match = false; Coop.Leave(); run = RunState.Load(); if (run == null) { ShowMenu(); return; } map = run.Map(); if (run.finale) Finale(); else OpenMap(); }
        public void OpenMap() { phase = Phase.Map; Time.timeScale = 1; Time.fixedDeltaTime = .02f; run.Save(); HUD.Show(false); if (stageCar) Destroy(stageCar); AudioMan.Music("music_menu"); Menu.I.Map(); }
        public bool CanEnter(MapNode n) { if (n.row != run.row + 1) return false; if (run.row < 0) return true; var at = map[run.row, run.col]; return at == null || at.next.Contains(n.col); }

        public void Enter(MapNode n)
        {
            if (RoadPick(n)) return;
            node = n; run.row = n.row; run.col = n.col; run.path.Add(n.col); run.rerolls = 0;
            if (n.type == NodeType.Event && n.row >= 2 && run.Rng(61).NextDouble() < .18) n = node = new MapNode { row = n.row, col = n.col, type = NodeType.Fight, ambush = true };
            switch (n.type)
            {
                case NodeType.Event: phase = Phase.Choice; Menu.I.Event(PickEvent()); break; case NodeType.Shop: phase = Phase.Choice; Menu.I.Shop(); break; case NodeType.Repair: phase = Phase.Choice; Menu.I.Repair(); break; case NodeType.Market: phase = Phase.Choice; Menu.I.Market(); break;
                case NodeType.Crate: phase = Phase.Choice; run.scrap += 15; Menu.I.Reward("SUPPLY CRATE", "Take one. You also pocket 15 scrap.", .35f); break; default: BeginFight(); break;
            }
        }
        RoadEvent PickEvent()
        {
            var r = run.Rng(31); if (run.seen.Count >= RoadEvent.All.Length) run.seen.Clear(); int i; do i = r.Next(RoadEvent.All.Length); while (run.seen.Contains(i)); run.seen.Add(i); return RoadEvent.All[i];
        }

        void BeginFight()
        {
            if (RoadGear()) return;
            StopAllCoroutines(); Time.timeScale = 1; Clear(); phase = Phase.Intro; matchTime = 0; var T = GameTuning.I; DropArena(); var r = run.Rng(5);
            bool vale = run.vale && node.type != NodeType.Boss; if (vale) { run.vale = false; run.valeSeen = true; Arena.ValeFound = true; Career.Raise("vale", 1); }
            for (int i = 0; i < 4; i++) { DropArena(); int sd = r.Next(1 << 20); if (Cheats.Seed >= 0) sd = Cheats.Seed + i; SetArena(Arena.Generate(Cheats.Biome >= 0 ? Cheats.Biome : vale ? 4 : run.act, sd)); if (arena.nav.Reachable > 330) break; } // reject layouts that strand too much floor
            arena.SpawnPickups(); arena.SpawnExtras(); Jumbotron.Build(arena); if (!vale && !run.valeSeen && !run.vale && node.type != NodeType.Boss && run.Rng(88).NextDouble() < .3f) { Vector3 far = Vector3.zero; for (int i = 0; i < 30; i++) { var q = arena.nav.Random(); if (q.y < .5f && q.magnitude > far.magnitude && (q - arena.playerStart).magnitude > 60) far = q; } if (far != Vector3.zero) RuneStone.Create(arena.transform, far, Mathf.Atan2(-far.x, -far.z) * Mathf.Rad2Deg, true); }
            var p = arena.nav.Nearest(arena.playerStart); var m = run.Build(); float max = run.MaxHealth; player = Vehicle.Spawn(run.coop > 0 ? Coop.VanDef : T.vehicles[run.car], run.coop > 0 ? new Color(.08f, .1f, .16f) : GameTuning.Paint(run.paint), p + Vector3.up * .6f, Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z) + Vector3.forward * .01f), run.coop > 0 ? "SWAT VAN" : "YOU", true, m, max, 0, MyKit(run.car)); if (run.coop > 0) SwatVan.Fit(player); player.health = max * run.hp; player.RefreshPlates(); player.RestoreDamage(run.flats, run.panels);
            int sig = (int)player.def.weapon; if (run.weapons[sig] > 0) player.Give(sig, run.weapons[sig]); for (int i = 0; i < GameTuning.Guns; i++) if (i != sig && run.weapons[i] > 0) player.Give(i, run.weapons[i]);
            player.gameObject.AddComponent<PlayerDriver>(); vehicles.Add(player); enc = Encounter.Create(this, node.type); cam.target = player; cam.Snap(); Menu.I.Hide(); HUD.Show(true); HUD.I.Bind(player); AudioMan.Music(node.type == NodeType.Boss ? (run.finale ? "music_finale" : "music_boss") : Song(run.act)); Highlights.Fight(arena); StartCoroutine(Intro());
        }
        /// <summary>Each act has its own battle song; deathmatch arenas borrow them.</summary>
        static string Song(int i) { return i == 1 ? "music_battle_2" : i == 2 || i == 3 ? "music_battle_3" : "music_battle"; }

        IEnumerator Intro()
        {
            HUD.Title(enc.Title, enc.Brief); yield return new WaitForSeconds(2.1f); HUD.Big(node != null && node.type == NodeType.Range ? "GO!" : "WRECK 'EM", .9f); AudioMan.UI("go"); phase = Phase.Fight;
        }
        public int EnemiesAlive { get { int n = 0; foreach (var v in vehicles) if (v && (!v.isPlayer || Net.Foes) && !v.human && v.Alive) n++; return n; } }
        public void AddScrap(int n) { if (run == null) return; run.scrap += n; HUD.ScrapTick(n); }

        public void OnDeath(Vehicle v, Vehicle by, string src)
        {
            if (match && Net.Fight) by = Net.I.Latest(by); if (v.role == Role.Hauler && enc) enc.caught = true; if (v.loot > 0 && by != null) { ScrapBit.Burst(v.Center, v.loot, true); v.loot = 0; } if (GangDeath(v, by, src)) return; bool trap = by == null && Hazards.Is(src); if (trap && !v.isPlayer && !Derby) HUD.Feed(src, "flattened", v.driver, false, false);
            if (v.isPlayer) { Highlights.Wrecked(v, by); HUD.Feed(by != null ? by.driver : trap ? src : "YOU", by != null ? src : trap ? "wrecked" : "wrecked yourself", by != null || trap ? "YOU" : "", false, true); if (Derby) MatchDeath(v, by, src); if (Net.Fight) { fellTo = by != null ? by.driver + ", " + src.ToLower() : trap ? "the " + src.ToLower() : "your own explosives"; StartCoroutine(match ? Comeback(by) : Spectate(by)); return; } StartCoroutine(Wrecked(by != null ? by.driver + ", " + src.ToLower() : trap ? "the " + src.ToLower() : "your own explosives")); return; }
            if (v.human && !match) { HUD.Toast(v.driver + " IS WRECKED", Kit.Red); return; } if (by != null && by.isPlayer) Highlights.Kill(v, src);
            if (Derby) HUD.Feed(by != null ? by.driver : v.driver, by != null ? src : "wrecked", by != null ? v.driver : "", by != null && by.isPlayer, false);
            if (match) { MatchDeath(v, by, src); StartCoroutine(Forget(v)); return; }
            if (enc && (by != null || trap)) { enc.Killed(v); if (by != null && by.isPlayer) { run.kills++; HUD.Kill(v); } else if (v.elite || v.boss) HUD.Toast(v.driver + " WRECKED", new Color(1, .72f, .2f)); } StartCoroutine(Forget(v));
        }
        IEnumerator Forget(Vehicle v) { yield return new WaitForSeconds(2); vehicles.Remove(v); }

        float lastKill = -9;
        /// <summary>Slow motion for kills that took skill: one huge hit, a long shot, mid-air, or two at once.</summary>
        public void PlayerKill(Vehicle v, float before, string src)
        {
            Career.Add("wrecks"); if (src == "Ramming") Career.Add("rams"); var T = GameTuning.I; bool direct = src != "Fire" && src != "Toxic sludge" && src != "Arc" && src != "Spite" && src != "Gun drone"; bool twin = Time.time - lastKill < .6f; lastKill = Time.time; if (!direct || phase != Phase.Fight) { Highlights.Style(null); return; } float dist = Vector3.Distance(v.Center, player.Center);
            string why = twin ? "DOUBLE KILL" : before >= v.maxHealth * T.cleanShare ? (src == "Ramming" ? "FLATTENED" : "ONE SHOT") : player.manned && dist > T.cleanRange ? "LONG SHOT" : !player.car.Grounded && player.car.AirTime > .35f ? "AIRBORNE" : null; Highlights.Style(why); if (why == null) return; Career.Add("clean");
            if (SlowMo.Trigger(T.killSpeed, T.killSeconds, v)) HUD.Moment("CLEAN KILL", why + (why == "LONG SHOT" ? "  " + Mathf.RoundToInt(dist) + " M" : ""), Kit.Amber);
        }

        public void Cleared() { if (phase != Phase.Fight) return; if (Net.Hosting) Net.I.SendClear(); StartCoroutine(ClearedRoutine()); }
        IEnumerator ClearedRoutine()
        {
            phase = Phase.Cleared; ScrapBit.Vacuum = true; bool range = node.type == NodeType.Range, swept = range && TargetRange.Left <= 0; bool fled = enc.goal == Goal.Convoy && !enc.caught; HUD.Big(fled ? "IT GOT AWAY" : range ? (swept ? "ALL TARGETS DOWN" : "TIME!") : node.type == NodeType.Boss ? (run.finale ? "MECH WRECKED" : "BOSS WRECKED") : Derby ? (match && matchTeams ? "YOUR TEAM WINS" : "LAST ONE ROLLING") : "CLEARED", 2.2f); AudioMan.UI("win"); if (!Net.On) { Time.timeScale = .35f; Time.fixedDeltaTime = .007f; } yield return new WaitForSecondsRealtime(.9f); Time.timeScale = 1; Time.fixedDeltaTime = .02f; yield return new WaitForSeconds(1.9f);
            if (match) { FinishMatch(true); yield break; } if (GangCleared()) yield break; foreach (var b in ScrapBit.All.ToArray()) b.Collect(); run.hp = Net.On && !player.Alive ? Revive : Mathf.Max(.02f, player.health / player.maxHealth); if (Net.I) Net.I.FightOver(); run.flats = player.FlatMask; run.panels = player.PanelMask; run.time += matchTime; run.fights++; phase = Phase.Choice; HUD.Show(false);
            if (node.type == NodeType.Boss) Career.Add("bosses"); if (node.type == NodeType.Boss && run.finale) { if (Net.Villains) GangFinish(Net.HeroSlot); else Finish(true, ""); yield break; }
            if (node.type == NodeType.Boss) { run.Heal(.6f); run.flats = 0; run.scrap += 40; var off = run.PullBad(); Menu.I.Reward(EnemyKind.BossName[run.act] + " IS SCRAP", "Pick a trophy. 60% armor repaired, new tires, +40 scrap" + (off != null ? ", and the " + off.name + " is gone." : "."), .62f); } else if (range) { if (swept) { Career.Add("range"); var prize = run.Prize(GameTuning.I.rangeLuck); if (prize != null) run.Take(prize); else run.scrap += 60; Menu.I.Prize("RANGE CLEARED", "Every target down with " + Mathf.CeilToInt(enc.timer) + "s to spare. The range owner hands over a prize.", prize); } else { int pay = TargetRange.Hit * GameTuning.I.rangeScrap; run.scrap += pay; Menu.I.Result("TIME'S UP", "You smashed " + TargetRange.Hit + " of " + TargetRange.Total + " targets. The range owner pays " + pay + " scrap for the damage.\n\nHit every target next time for a rare prize."); } TargetRange.Clear(); }
            else if (fled) { run.scrap += 10; Menu.I.Result("THE HAULER GOT AWAY", "It crashes through the gate and is gone, dropping a few things on the way. +10 scrap.\n\nWreck it in time and you get its cargo."); }
            else if (enc.goal == Goal.Convoy) { run.scrap += 25; run.Heal(.08f); Menu.I.Reward("CONVOY WRECKED", "The cargo is yours: 25 scrap, and a better class of upgrade.", .32f); }
            else if (node.ambush) { run.Heal(.08f); Menu.I.Reward("AMBUSH SURVIVED", "They brought good parts. Pick one.", .18f); }
            else if (node.type == NodeType.Elite) Menu.I.Reward("ELITE WRECKED", "Pick one. Elites carry better parts.", .3f); else { run.Heal(.08f); Menu.I.Reward("FIGHT WON", "Field repair: +8% armor. Now bolt on one upgrade.", 0); }
        }
        /// <summary>Called when a node is finished, whatever kind it was.</summary>
        public void Leave()
        {
            if (RoadWait()) return;
            if (node.type == NodeType.Boss && run.act == RunState.Acts - 1) { Finale(); return; }
            if (node.type == NodeType.Boss) { run.act++; run.row = -1; run.col = 2; run.path.Clear(); map = run.Map(); } OpenMap();
        }

        /// <summary>All three bosses are wrecked: Magnus loses his temper (the cutscene), then the fight against his mech. The run is saved
        /// here, so quitting during it brings you back to this point.</summary>
        public void Finale()
        {
            StopAllCoroutines(); run.finale = true; run.act = RunState.Acts - 1; run.row = RunState.Rows - 1; run.col = 2; run.rerolls = 0; run.bet = false; run.Save();
            phase = Phase.Choice; Time.timeScale = 1; Time.fixedDeltaTime = .02f; Clear(); SlagBowl.Intro.PlayFinale(() => { node = new MapNode { row = run.row, col = 2, type = NodeType.Boss }; BeginFight(); });
        }

        IEnumerator Wrecked(string by)
        {
            if (phase != Phase.Fight) yield break; phase = Phase.Over; HUD.Big("WRECKED", 2.4f); AudioMan.UI("lose"); Time.timeScale = .28f; Time.fixedDeltaTime = .0056f; yield return new WaitForSecondsRealtime(1.5f); Time.timeScale = 1; Time.fixedDeltaTime = .02f; yield return new WaitForSeconds(1.4f); run.time += matchTime; if (match) FinishMatch(false); else Finish(false, by);
        }
        void Finish(bool win, string by)
        {
            phase = Phase.Over; int rows = run.act * RunState.Rows + Mathf.Max(0, run.row); chromeEarned = Mathf.RoundToInt((rows * 6 + run.act * 40 + run.kills + (win ? 200 : 0)) * (1 + .2f * run.heat)); Chrome += chromeEarned; if (win && run.heat >= MaxHeat) PlayerPrefs.SetInt("maxheat", Mathf.Min(5, run.heat + 1)); if (rows > RunState.Best) PlayerPrefs.SetInt("best_stop", rows);
            Career.Add("runs"); Career.Add("chrome", chromeEarned); if (win) { Career.Raise("heat", MaxHeat); Career.Add("wins"); } RunState.Delete(); HUD.Show(false); if (Net.On) { Net.I.RoadDone(); Menu.I.Results(win, by); } else Highlights.Reel(() => Menu.I.Results(win, by));
        }
        public void Abandon() { Pause(false); if (phase == Phase.Over) return; if (match || Net.On) { ShowMenu(); return; } Finish(false, "cold feet"); }

        public void Pause(bool on) { paused = on; if (Net.On) { Time.timeScale = 1; Time.fixedDeltaTime = .02f; AudioListener.pause = false; return; } /* the others play on */ Time.timeScale = on ? 0 : 1; AudioListener.pause = on; if (!on) Time.fixedDeltaTime = .02f; }

        void Update()
        {
            GameInput.Poll(); OnlineRules(); if (Fighting) { matchTime += Time.deltaTime; }
            if ((phase == Phase.Fight || phase == Phase.Intro) && GameInput.PauseDown) { if (paused) Menu.I.Resume(); else { Pause(true); Menu.I.PauseScreen(); } }
            bool free = phase != Phase.Fight && phase != Phase.Intro && phase != Phase.Cleared || paused || Picking || Cheats.PanelOpen; Cursor.visible = free && !GameInput.GamepadActive; Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            if (phase == Phase.Menu && Menu.I) { if (!Menu.LiveDerby || Menu.I.showroom || !Menu.I.canvas.gameObject.activeSelf) Attract.End(); else Attract.Begin(); }
            if (phase == Phase.Menu && stageCar && !Attract.On)
            {
                Showroom.Frame(cam.cam, arena.stage); if (stageJet != null) stageJet.Set(Menu.I && Menu.I.flames, Mathf.Min(.05f, Time.unscaledDeltaTime));
            }
            foreach (var v in vehicles) if (v && v.Alive && !v.remote && v.transform.position.y < -15) v.car.Teleport(arena.nav.Nearest(v.transform.position) + Vector3.up * 2, Quaternion.identity);
        }
        void OnApplicationFocus(bool f) { if (!f && phase == Phase.Fight && !paused && !Net.On && !Application.isEditor) { Pause(true); Menu.I.PauseScreen(); } }
    }
}
