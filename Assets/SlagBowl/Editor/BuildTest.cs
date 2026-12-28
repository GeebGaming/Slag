using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Checks the builds (Builds.cs) outside Play mode: every bonus with one card too few and with enough, the cards that tie builds together, and how far a run gets with a build (DevBridge/build_test.txt).</summary>
    public static class BuildTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; static GameManager g;
        static Mods With(params string[] ids) { var r = new RunState(); r.ups.AddRange(ids); return r.Build(); }
        /// <summary>n cards of one build that change nothing the test measures: the count is set by hand.</summary>
        static Mods Only(Kin k, int n) { var m = new Mods(); m.kin[(int)k] = n; return m; }
        static Vehicle Car(bool me, Mods m, float z = 0, float hp = 1000) { var v = Vehicle.Spawn(GameTuning.I.vehicles[0], GameTuning.Paints[me ? 0 : 3], new Vector3(0, -899.4f, z), Quaternion.identity, me ? "YOU" : "Rival", me, m ?? new Mods(), hp, me ? 0 : 1, -1); Set(v, "shield", 0f); g.vehicles.Add(v); if (me) g.player = v; Ground(v, true); return v; }
        static void Set(object o, string f, object x) { o.GetType().GetField(f, F).SetValue(o, x); } static T Read<T>(object o, string f) { return (T)o.GetType().GetField(f, F).GetValue(o); }
        static void Ground(Vehicle v, bool on) { typeof(CarController).GetProperty("Grounded").SetValue(v.car, on); }
        static float Hit(Vehicle by, Vehicle on, string src, float dmg = 10) { float h = on.health; on.Damage(dmg, by, on.Center, src, false); return h - on.health; }
        static void Clear() { foreach (var v in g.vehicles.ToArray()) if (v) Object.DestroyImmediate(v.gameObject); g.vehicles.Clear(); }

        /// <summary>Plays the reward screens of many made-up runs, all at plain luck.</summary>
        static (float first, float second, float two, float[] lead, string text) Runs(bool follow, int N)
        {
            int three = 0, last = 0, two = 0; float at3 = 0, at5 = 0; var lead = new float[BuildSet.Kinds]; for (int s = 0; s < N; s++)
            {
                var r = new RunState { seed = s * 7 + 1 }; r.weapons[0] = 1; var pick = new System.Random(s); int t3 = 0, t5 = 0;
                for (int i = 0; i < 15; i++) { r.act = i / 5; r.row = i % 5; var l = r.Offers(3, 100, 0); var o = l[pick.Next(l.Count)]; if (follow) o = l.OrderByDescending(q => q.up == null ? 0 : BuildSet.Of(q.up.id).Select(x => { int n = x.Count(r); return n >= BuildSet.Second ? .5f : n + 1; }).DefaultIfEmpty(0).Max()).First(); r.Take(o); int most = BuildSet.All.Max(x => x.Count(r)); if (most >= BuildSet.First && t3 == 0) t3 = i + 1; if (most >= BuildSet.Second && t5 == 0) t5 = i + 1; }
                if (t3 > 0) { three++; at3 += t3; } if (t5 > 0) { last++; at5 += t5; } if (BuildSet.All.Count(x => x.Count(r) >= BuildSet.Second) >= 2) two++; lead[(int)BuildSet.All.OrderByDescending(x => x.Count(r)).First().kin] += 1f / N;
            }
            return ((float)three / N, (float)last / N, (float)two / N, lead, "first bonus " + three * 100 / N + "% (reward " + (at3 / Mathf.Max(1, three)).ToString("0.0") + "), second " + last * 100 / N + "% (reward " + (at5 / Mathf.Max(1, last)).ToString("0.0") + "), two finished " + two * 100 / N + "%; fullest: " + string.Join(", ", BuildSet.All.Select(x => x.name + " " + Mathf.RoundToInt(lead[(int)x.kin] * 100))));
        }
        /// <summary>The same made-up runs at several settings, to choose from (DevBridge/build_sweep.txt).</summary>
        public static string Sweep()
        {
            int second = BuildSet.Second; double lean = BuildSet.Lean; var b = new StringBuilder(); try { foreach (int s in new[] { 5, 6, 7 }) foreach (double l in new[] { 0, .1, .15, .25 }) { BuildSet.Second = s; BuildSet.Lean = l; b.AppendLine("second " + s + ", lean " + l + "\n   follow: " + Runs(true, 100).text + "\n   random: " + Runs(false, 100).text); } }
            finally { BuildSet.Second = second; BuildSet.Lean = lean; } File.WriteAllText("DevBridge/build_sweep.txt", b.ToString()); return b.ToString();
        }

        [MenuItem("Slag Bowl/Test Builds")] static void Go() { Debug.Log(Run()); }
        public static string Run()
        {
            if (Application.isPlaying) return "stop Play mode first"; var b = new StringBuilder(); int bad = 0; void Is(string what, bool ok) { if (!ok) bad++; b.AppendLine((ok ? "ok   " : "FAIL ") + what); } bool Near(float x, float y) { return Mathf.Abs(x - y) < .02f * Mathf.Max(1, y); }
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var was = GameManager.I; var state = Random.state; bool log = Debug.unityLogger.logEnabled; var hud = HUD.I;
            try
            {
                Random.InitState(5); g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; g.run = new RunState { seed = 7 }; g.phase = GameManager.Phase.Fight; HUD.I = null; HUD.Create();
                // the lists
                foreach (var s in BuildSet.All) foreach (var id in s.ids) if (Upgrade.Get(id).id != id) Is(s.name + " lists a card that does not exist: " + id, false); foreach (var u in Upgrade.All.Concat(Upgrade.Earned)) if (BuildSet.Of(u.id).Count > 2) Is(u.id + " is in more than two builds", false);
                Is("card ids unique", Upgrade.All.Concat(Upgrade.Earned).Select(u => u.id).Distinct().Count() == Upgrade.All.Length + Upgrade.Earned.Length); Is("order matches the enum", BuildSet.All.Select((s, i) => (int)s.kin == i).All(x => x)); foreach (var s in BuildSet.All) { int room = Upgrade.All.Where(u => s.Has(u.id)).Sum(u => u.max); Is(s.name + ": " + s.ids.Length + " cards, " + room + " copies to find", room >= 7); }
                // Bullet Storm
                foreach (int n in new[] { 2, 3 }) { var me = Car(true, Only(Kin.Storm, n)); var r = Car(false, null, 20, 90000); float a = Hit(me, r, "Machine gun"), c = 0; for (int i = 0; i < 80; i++) c = Hit(me, r, "Machine gun"); Is(n + " Bullet Storm cards: first hit " + a + ", after 80 hits " + c, Near(a, 10) && Near(c, n < 3 ? 10 : 15)); Clear(); }
                foreach (int n in new[] { 5, 6 }) { var me = Car(true, Only(Kin.Storm, n)); me.fireMg = true; float clock = 50; var gun = typeof(Vehicle).GetMethod("MachineGun", F); for (int i = 0; i < 1200; i++) { clock += 1 / 60f; Vehicle.TestClock = clock; gun.Invoke(me, null); if (me.overheated) break; } Is(n + " Bullet Storm cards, 20 s of fire: overheated " + me.overheated, me.overheated == (n < 6)); Vehicle.TestClock = -1; Clear(); }
                { var me = Car(true, With("redhot")); var r = Car(false, null, 20); me.heat = 1; Is("Red Hot at full heat", Near(Hit(me, r, "Machine gun"), 14)); Clear(); }
                // Wrecking Ball
                foreach (int n in new[] { 2, 3, 6 }) { var me = Car(true, Only(Kin.Ball, n)); var r = Car(false, null, 20, 90000); me.car.turbo = 0; float a = Hit(me, r, "Ramming"), t = me.car.turbo, c = 0; for (int i = 0; i < 20; i++) c = Hit(me, r, "Ramming"); float fl = Hit(me, r, "Wrecking flail"); Is(n + " Wrecking Ball cards: turbo back " + t + ", first ram " + a + ", 21st " + c + ", flail " + fl, Near(t, n < 3 ? 0 : 12) && Near(a, 10) && Near(c, n < 6 ? 10 : 20) && Near(fl, n < 6 ? 10 : 20)); Clear(); }
                Is("rams alone can never pay for turbo (" + BuildSet.RamTurbo / .55f + " a second back, " + GameTuning.I.turboDrain + " used)", BuildSet.RamTurbo / .55f < GameTuning.I.turboDrain);
                { var me = Car(true, With("weight", "plate", "plate")); var r = Car(false, null, 20); Is("Dead Weight with +40% armor", Near(Hit(me, r, "Ramming"), 14) && Near(Hit(me, r, "SIEGE CANNON"), 10)); Clear(); }
                { var me = Car(true, With("sling")); var r = Car(false, null, 20); float a = Hit(me, r, "Ramming"); Set(me.car, "miniT", 1f); Is("Slingshot", Near(a, 10) && Near(Hit(me, r, "Ramming"), 16)); Clear(); }
                { var me = Car(true, With("dive")); var r = Car(false, null, 20); float a = Hit(me, r, "Ramming"); Ground(me, false); Is("Dive Bomb", Near(a, 10) && Near(Hit(me, r, "Ramming"), 17.5f)); Clear(); }
                // Sideways
                foreach (int n in new[] { 2, 3, 6 }) { var me = Car(true, Only(Kin.Sideways, n)); var r = Car(false, null, 20); me.Give(0, 1); me.Give(2, 1); me.charge[0] = me.charge[2] = 0; me.MiniTurbo(2); float c2 = me.charge[2]; me.MiniTurbo(3); Is(n + " Sideways cards: hit " + Hit(me, r, "SIEGE CANNON").ToString("0.0") + ", guns after an orange boost " + c2 + ", after a red one " + me.charge[0] + " and " + me.charge[2], c2 == 0 && me.charge[2] == (n < 6 ? 0 : 1) && me.charge[0] == me.charge[2]); Is("  damage", Near(Hit(me, r, "SIEGE CANNON"), n < 3 ? 10 : 12.5f)); Clear(); }
                // Dirty Tricks
                foreach (int n in new[] { 2, 3 }) { var me = Car(true, Only(Kin.Tricks, n)); var r = Car(false, null, 20); float a = Hit(me, r, "Machine gun"); r.Poison(me, 5, 1); Is(n + " Dirty Tricks cards: clean rival " + a + ", poisoned " + Hit(me, r, "Machine gun"), Near(a, 10) && Near(Hit(me, r, "Machine gun"), n < 3 ? 10 : 12)); Clear(); }
                foreach (int n in new[] { 5, 6 }) { var me = Car(true, Only(Kin.Tricks, n)); me.mines = 0; var tick = typeof(Vehicle).GetMethod("TickBuild", F); for (int i = 0; i < 1000; i++) tick.Invoke(me, new object[] { .1f }); Is(n + " Dirty Tricks cards: mines after 100 s " + me.mines + ", tank speed " + me.TankSpeed, me.mines == (n < 6 ? 0 : GameTuning.I.mineMax) && me.TankSpeed == (n < 6 ? 1 : 2)); Clear(); }
                { var me = Car(true, With("chem")); var r = Car(false, null, 20); r.Poison(me, 5, 1); float a = Hit(me, r, "Toxic sludge"); r.Ignite(me, 5); Is("Bad Chemistry", Near(a, 10) && Near(Hit(me, r, "Toxic sludge"), 20) && Near(Hit(me, r, "Fire"), 20) && Near(Hit(me, r, "Machine gun"), 10)); Clear(); }
                // Heavy Arsenal
                foreach (int n in new[] { 2, 3 }) { var me = Car(true, Only(Kin.Arsenal, n)); me.Give(0, 1); me.Give(2, 1); var roof = typeof(Vehicle).GetMethod("RoofBonus", F); float X(int w) { me.current = w; me.charge[w] = 2; return (float)roof.Invoke(me, null); } float a = X(0), c = X(0), d = X(2), e = X(2); Is(n + " Heavy Arsenal cards: same gun " + a + ", " + c + ", switched " + d + ", again " + e, a == 1 && c == 1 && Near(d, n < 3 ? 1 : 1.4f) && e == 1); Clear(); }
                foreach (int n in new[] { 5, 6 }) { var me = Car(true, Only(Kin.Arsenal, n)); me.Give(2, 1); me.charge[2] = 0; var bk = typeof(Vehicle).GetMethod("BuildKill", F); bk.Invoke(me, new object[] { "Machine gun" }); float a = me.charge[2]; bk.Invoke(me, new object[] { GameTuning.I.weapons[2].name }); Is(n + " Heavy Arsenal cards: charge after a machine gun wreck " + a + ", after a cannon wreck " + me.charge[2], a == 0 && me.charge[2] == (n < 6 ? 0 : 1)); Clear(); }
                { var me = Car(true, With("last")); me.Give(2, 1); var roof = typeof(Vehicle).GetMethod("RoofBonus", F); me.charge[2] = 1; float a = (float)roof.Invoke(me, null); me.charge[2] = 0; Is("Last Round", a == 1 && Near((float)roof.Invoke(me, null), 1.5f)); Clear(); }
                // Air Show
                foreach (int n in new[] { 2, 3 }) { var me = Car(true, Only(Kin.Air, n)); me.Give(2, 1); me.charge[2] = 0; me.Trick(); Is(n + " Air Show cards: charge after a flip " + me.charge[2], me.charge[2] == (n < 3 ? 0 : 1)); Clear(); }
                foreach (int n in new[] { 5, 6 }) { var me = Car(true, Only(Kin.Air, n)); var r = Car(false, null, 20); Set(me, "landedAt", -99f); float a = Hit(r, me, "Machine gun"); Ground(me, false); float c = Hit(r, me, "Machine gun"); Ground(me, true); me.Landed(.6f); float d = Hit(r, me, "Machine gun"); Is(n + " Air Show cards: hit on the ground " + a + ", in the air " + c + ", just landed " + d, Near(a, 10) && Near(c, n < 6 ? 10 : 5) && Near(d, c)); Clear(); }
                // Last Legs
                foreach (int n in new[] { 2, 3 }) { var me = Car(true, Only(Kin.Legs, n)); float a = me.HurtRecharge; me.health = me.maxHealth * .4f; Is(n + " Last Legs cards: recharge " + a + ", hurt " + me.HurtRecharge, a == 1 && me.HurtRecharge == (n < 3 ? 1 : 1.5f)); Clear(); }
                { var me = Car(true, Only(Kin.Legs, 6)); var r = Car(false, null, 20); me.health = 30; Hit(r, me, "SIEGE CANNON", 500); float a = me.health; Hit(r, me, "SIEGE CANNON", 500); Is("6 Last Legs cards: armor after a fatal hit " + a + ", then shielded " + me.health, a == 1 && me.health == 1); Set(me, "shield", 0f); Is("  a second fatal hit is not blocked", !(bool)typeof(Vehicle).GetMethod("CheatDeath", F).Invoke(me, new object[] { 500f })); Clear(); }
                { var me = Car(true, Only(Kin.Legs, 5)); Is("5 Last Legs cards: no second chance", !(bool)typeof(Vehicle).GetMethod("CheatDeath", F).Invoke(me, new object[] { 5000f })); Clear(); }
                { var me = Car(true, With("adren")); var r = Car(false, null, 20); me.mods.crit = 1; me.health = 500; Set(me, "critNext", -99f); Hit(me, r, "Machine gun"); Hit(me, r, "Machine gun"); Is("Adrenaline: " + (me.health - 500) + " armor from two quick double hits", Near(me.health - 500, 2)); Clear(); }
                { var foe = Car(false, null, 20); var me = Car(true, null); Is("a rival without cards hits as before", Near(Hit(foe, me, "Ramming"), 10) && Near(Hit(me, foe, "Machine gun"), 10)); Clear(); }
                // runs of 15 rewards (about what a route through three acts gives): a player who follows the fullest build should finish one, a random one should not count on it
                var f = Runs(true, 250); var x0 = Runs(false, 250); b.AppendLine("     following a build: " + f.text); b.AppendLine("     picking at random: " + x0.text);
                Is("a build can be finished", f.first > .95f && f.second > .8f); Is("two finished builds are not the norm", f.two < .6f); Is("random picks finish one in under two thirds of runs", x0.second < .66f); Is("every build turns up", f.lead.All(q => q > .03f));
                { var r = new RunState { seed = 3 }; string A() { return string.Join(",", r.Offers(3, 100, 0).Select(o => o.Name)); } r.ups.Add("oil"); Is("same run, same offers", A() == A()); }
            }
            catch (System.Exception e) { bad++; b.AppendLine("ERROR " + e); }
            finally { Vehicle.TestClock = -1; if (HUD.I && HUD.I != hud) Object.DestroyImmediate(HUD.I.gameObject); HUD.I = hud; GameManager.I = was; Random.state = state; Debug.unityLogger.logEnabled = log; if (g) Object.DestroyImmediate(g.gameObject); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            string all = (bad == 0 ? "ALL PASSED\n" : bad + " FAILED\n") + b; File.WriteAllText("DevBridge/build_test.txt", all); return all;
        }
    }
}
