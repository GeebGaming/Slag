using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Editor-only, hand-stepped checks for loose props, the double flail, the Predator missile and the new weapons and upgrades.
    /// Results go to DevBridge/batch_test.txt. Run from Crash Crew → Test Props, Flail, Predator, Weapons.</summary>
    public static class BatchTest
    {
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        const float Dt = .02f;
        [MenuItem("Crash Crew/Test Props, Flail, Predator, Weapons")] static void Menu() { Debug.Log(Run("all")); }

        static GameManager g; static System.Reflection.MethodInfo fu = typeof(CarController).GetMethod("FixedUpdate", F);
        static void Step(float secs, params Vehicle[] cars) { for (float t = 0; t < secs; t += Dt) { foreach (var v in cars) if (v && v.car.enabled) fu.Invoke(v.car, null); Physics.Simulate(Dt); } }
        static Vehicle Car(Vector3 at, Quaternion q, bool player, Mods m = null) { var T = GameTuning.I; var v = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], at, q, player ? "YOU" : "Rival", player, m ?? new Mods(), 400, player ? 0 : 1, -1); typeof(Vehicle).GetField("shield", F).SetValue(v, 0f); g.vehicles.Add(v); if (player) g.player = v; return v; }
        /// <summary>Edit mode never runs Invoke, so finish any destructible that has been killed.</summary>
        static int Pops() { int n = 0; var dead = typeof(Destructible).GetField("dead", F); var pop = typeof(Destructible).GetMethod("Pop", F); for (int round = 0; round < 10; round++) { bool any = false; foreach (var d in Object.FindObjectsByType<Destructible>(FindObjectsSortMode.None)) if (d && (bool)dead.GetValue(d) && d.GetComponentInChildren<Collider>() && d.GetComponentInChildren<Collider>().enabled) { pop.Invoke(d, null); n++; any = true; } if (!any) break; } return n; }

        public static string Run(string what)
        {
            var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            var mode = Physics.simulationMode; bool log = Debug.unityLogger.logEnabled; float fdt = Time.fixedDeltaTime;
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.run = new RunState { seed = 7 }; g.phase = GameManager.Phase.Fight; HUD.I = null; HUD.Create(); Debug.unityLogger.logEnabled = false;
                if (what == "all" || what.Contains("props")) Props(b);
                if (what == "all" || what.Contains("flail")) Flails(b);
                if (what == "all" || what.Contains("predator")) Predators(b);
                if (what == "all" || what.Contains("arms")) Arms(b);
                if (what == "all" || what.Contains("cheats")) CheatArenas(b);
            }
            catch (System.Exception x) { b.AppendLine("TEST CRASHED: " + x); }
            finally
            {
                Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; Time.timeScale = 1; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); HUD.I = null; GameManager.I = null; g = null;
            }
            Directory.CreateDirectory("DevBridge"); File.WriteAllText("DevBridge/batch_test.txt", b.ToString()); return b.ToString();
        }

        // ------------------------------------------------------------------ loose crates and barrels
        static void Props(StringBuilder b)
        {
            b.AppendLine("LOOSE PROPS");
            for (int bio = 0; bio < 3; bio++)
            {
                var ar = Arena.Generate(bio, 40 + bio); g.arena = ar; Physics.SyncTransforms(); var props = ar.GetComponentsInChildren<Prop>(); int loose = 0, crates = 0, barrels = 0, still = 0; foreach (var p in props) if (p.GetComponent<Destructible>()) { loose++; if (p.GetComponent<Destructible>().explosive) barrels++; else crates++; }
                var y0 = new System.Collections.Generic.Dictionary<Prop, float>(); foreach (var p in props) y0[p] = p.transform.position.y; Step(3); int fell = 0; float drift = 0; foreach (var p in props) { if (!p) continue; if (p.body.IsSleeping() || p.body.linearVelocity.magnitude < .05f) still++; if (p.transform.position.y < -5) fell++; drift = Mathf.Max(drift, Mathf.Abs(p.transform.position.y - y0[p])); }
                b.AppendLine(string.Format("{0}: {1} loose ({2} crates, {3} barrels; cap {4}), after 3 s settling {5} of {6} props at rest, {7} fell through the floor, biggest settle {8:0.00} m", Arena.Names[bio], loose, crates, barrels, GameTuning.I.looseProps, still, props.Length, fell, drift));
                if (bio < 2) Object.DestroyImmediate(ar.gameObject);
            }
            // ramming: a car at speed into a crate and into a barrel on open flat ground far from the arena
            var gr = GameObject.CreatePrimitive(PrimitiveType.Cube); gr.transform.position = new Vector3(0, -500.5f, 0); gr.transform.localScale = new Vector3(600, 1, 600);
            GameObject Box(Vector3 at, bool barrel) { var go = barrel ? GameObject.CreatePrimitive(PrimitiveType.Cylinder) : GameObject.CreatePrimitive(PrimitiveType.Cube); go.transform.position = at; if (barrel) go.transform.localScale = new Vector3(1.1f, .7f, 1.1f); else go.transform.localScale = Vector3.one * 1.7f; var d = go.AddComponent<Destructible>(); d.hp = barrel ? 8 : 3; d.explosive = barrel; Prop.Loosen(go, barrel ? 60 : 72, barrel ? PropKind.Can : PropKind.Box); return go; }
            foreach (var (speed, barrel) in new[] { (9f, false), (25f, false), (9f, true) })
            {
                var c = Car(new Vector3(0, -499.4f, -40), Quaternion.identity, true); var crate = Box(new Vector3(0, -499.1f, -20), barrel); Physics.SyncTransforms(); Step(.3f, c);
                c.car.Body.linearVelocity = Vector3.forward * speed; float before = speed, hit = 0; Vector3 p0 = crate.transform.position;
                for (int i = 0; i < 100; i++) { c.car.cmd = new DriveCommand { throttle = speed > 15 ? 1 : .35f }; Step(Dt, c); if (crate && hit == 0 && crate.GetComponent<Rigidbody>().linearVelocity.magnitude > 2) hit = c.car.Body.linearVelocity.magnitude; }
                int popped = Pops(); string fate = !crate ? "broke" : "knocked " + Vector3.Distance(p0, crate.transform.position).ToString("0.0") + " m";
                b.AppendLine(string.Format("car at {0:0} m/s into a {1}: {2}, car kept {3:0.0} m/s after 2 s (not stuck: {4})", speed, barrel ? "barrel" : "crate", fate + (popped > 0 ? " (popped)" : ""), c.car.Body.linearVelocity.magnitude, c.transform.position.z > -14 ? "drove past" : "STOPPED"));
                g.vehicles.Remove(c); Object.DestroyImmediate(c.gameObject); if (crate) Object.DestroyImmediate(crate);
            }
            // a car driving through a pile of 9 crates must not wedge
            { var c = Car(new Vector3(30, -499.4f, -40), Quaternion.identity, true); for (int i = 0; i < 9; i++) Box(new Vector3(30 + (i % 3 - 1) * 1.8f, -499.1f + (i / 3 == 2 ? 1.7f : 0), -22 + (i / 3) * 1.8f), false); Physics.SyncTransforms(); c.car.Body.linearVelocity = Vector3.forward * 14; for (int i = 0; i < 150; i++) { c.car.cmd = new DriveCommand { throttle = .6f }; Step(Dt, c); }
              b.AppendLine("car at 14 m/s into a pile of 9 crates: " + (c.transform.position.z > -10 ? "drove through, " : "STUCK, ") + "speed after 3 s " + c.car.Body.linearVelocity.magnitude.ToString("0.0") + " m/s, upright " + (c.transform.up.y > .7f)); g.vehicles.Remove(c); Object.DestroyImmediate(c.gameObject); }
            // a blast throws crates and sets off a chain of barrels
            {
                var crate = Box(new Vector3(60, -499.1f, 0), false); var bar = new GameObject[5]; for (int i = 0; i < 5; i++) bar[i] = Box(new Vector3(66 + i * 2.6f, -499.4f, 0), true); Physics.SyncTransforms();
                Explode.Damage(new Vector3(62.5f, -499.5f, 0), 6, 30, 9, null, null, "Test"); var cv = crate ? crate.GetComponent<Rigidbody>().linearVelocity.magnitude : -1; string hp0 = bar[0].GetComponent<Destructible>().hp.ToString("0"); int popped = Pops(); int left = 0; foreach (var x in bar) if (x && x.GetComponent<Collider>().enabled) left++;
                b.AppendLine(string.Format("rocket-sized blast 3.5 m from a crate: crate flung at {0:0.0} m/s; barrel line of 5 (2.6 m apart) from a blast at the first: {1} popped in a chain, {2} left (first barrel hp after the blast {3})", cv, 5 - left, left, hp0));
            }
            Object.DestroyImmediate(gr);
        }
        // ------------------------------------------------------------------ two wrecking flails
        static System.Reflection.MethodInfo ffu = typeof(Flail).GetMethod("FixedUpdate", F);
        static void Flails(StringBuilder b)
        {
            b.AppendLine("WRECKING FLAIL");
            var gr = GameObject.CreatePrimitive(PrimitiveType.Cube); gr.transform.position = new Vector3(0, -300.5f, 0); gr.transform.localScale = new Vector3(400, 1, 400); Physics.SyncTransforms();
            foreach (int copies in new[] { 1, 2 })
            {
                var me = Car(new Vector3(0, -299.4f, 0), Quaternion.identity, true, new Mods { flail = copies }); var fl = Object.FindObjectsByType<Flail>(FindObjectsSortMode.None);
                var rivals = new System.Collections.Generic.List<Vehicle>(); for (int i = 0; i < 10; i++) { float a = i * 36 * Mathf.Deg2Rad; var r = Car(new Vector3(Mathf.Cos(a) * 11, -299.4f, Mathf.Sin(a) * 11), Quaternion.Euler(0, -i * 36, 0), false); r.maxHealth = r.health = 5000; rivals.Add(r); }
                var all = new System.Collections.Generic.List<Vehicle>(rivals) { me }; float minGap = 99, maxGap = 0;
                for (int i = 0; i < 400; i++)
                {   // doughnuts in the middle of the ring: the balls whip out into the rivals
                    me.car.cmd = new DriveCommand { throttle = 1, steer = i % 200 < 100 ? 1 : -1, drift = i % 100 > 20 }; foreach (var v in all) fu.Invoke(v.car, null); foreach (var f in fl) if (f) ffu.Invoke(f, null); Physics.Simulate(Dt);
                    if (fl.Length == 2 && i > 30) { float gap = Vector3.Distance(fl[0].Ball, fl[1].Ball); minGap = Mathf.Min(minGap, gap); maxGap = Mathf.Max(maxGap, gap); }
                }
                float dealt = 0; foreach (var r in rivals) dealt += r.maxHealth - r.health;
                var sb = new StringBuilder(); for (int k = 0; k < fl.Length; k++) sb.Append((k > 0 ? ", " : "") + "ball " + (k + 1) + " hardest hit " + fl[k].LastHit.ToString("0") + " (top speed " + fl[k].TopSpeed.ToString("0") + " m/s)");
                b.AppendLine(string.Format("{0} cop{1}: {2} flail ball{3}; 8 s of doughnuts in a ring of 10 rivals dealt {4:0} damage in all; {5}{6}", copies, copies > 1 ? "ies" : "y", fl.Length, fl.Length > 1 ? "s" : "", dealt, sb, fl.Length == 2 ? string.Format("; balls stayed {0:0.0}-{1:0.0} m apart", minGap, maxGap) : ""));
                foreach (var v in all) { g.vehicles.Remove(v); Object.DestroyImmediate(v.gameObject); } foreach (var f in fl) if (f) Object.DestroyImmediate(f.gameObject);
            }
            Object.DestroyImmediate(gr);
        }

        // ------------------------------------------------------------------ predator missile
        static void Predators(StringBuilder b)
        {
            b.AppendLine("PREDATOR MISSILE");
            var gr = GameObject.CreatePrimitive(PrimitiveType.Cube); gr.transform.position = new Vector3(0, -700.5f, 0); gr.transform.localScale = new Vector3(500, 1, 500); Physics.SyncTransforms();
            { var plain = Car(new Vector3(0, -699.4f, 0), Quaternion.identity, true); b.AppendLine("without the upgrade: charges " + plain.predators + ", fire works: " + Predator.Fire(plain)); g.vehicles.Remove(plain); Object.DestroyImmediate(plain.gameObject); }
            var up = System.Array.Find(Upgrade.All, u => u.id == "predator"); b.AppendLine("upgrade: " + (up != null ? up.name + ", " + up.rarity + ", max " + up.max : "MISSING"));
            foreach (var (label, steer, boost) in new (string, System.Func<Vehicle, Predator, Vector2>, bool)[] {
                ("hands off", (me, p) => Vector2.zero, false),
                ("steered onto the rival", (me, p) => { var d = g.vehicles[1].transform.position - p.pos; return new Vector2(d.x, d.z) * .2f; }, false),
                ("steered + boost", (me, p) => { var d = g.vehicles[1].transform.position - p.pos; return new Vector2(d.x, d.z) * .2f; }, true) })
            {
                var m = new Mods(); up.apply(m); var me = Car(new Vector3(0, -699.4f, 0), Quaternion.identity, true, m); var riv = Car(new Vector3(34, -699.4f, 52), Quaternion.identity, false); riv.maxHealth = riv.health = 400; Physics.SyncTransforms(); Step(.3f, me, riv);
                int before = me.predators; bool ok = Predator.Fire(me); var pr = Predator.Live; bool again = Predator.Fire(me); Predator.SteerOverride = () => steer(me, pr); Predator.BoostOverride = () => boost; me.car.Body.linearVelocity = me.transform.forward * 15;
                float t = 0, carMoved = 0; var c0 = me.transform.position; while (pr && !pr.Done && t < 10) { pr.Step(Dt); me.car.cmd = default; Step(Dt, me, riv); t += Dt; } carMoved = Vector3.Distance(c0, me.transform.position);
                Vector3 hit = pr ? pr.HitAt : Vector3.zero; float miss = Vector2.Distance(new Vector2(hit.x, hit.z), new Vector2(riv.transform.position.x, riv.transform.position.z));
                b.AppendLine(string.Format("{0}: charges at spawn {1}, fired {2}, second shot in the same fight refused {3}, left {4}; flew {5:0.0} s (cap {6}), landed {7:0.0} m from the rival, rival took {8:0} damage, the car coasted {9:0.0} m with nobody driving", label, before, ok, !again, me.predators, t, Predator.MaxTime, miss, riv.maxHealth - riv.health, carMoved));
                if (pr) { pr.Step(1); } Predator.SteerOverride = null; Predator.BoostOverride = null; if (Predator.Live) Object.DestroyImmediate(Predator.Live.gameObject); Predator.Live = null;
                foreach (var v in new[] { me, riv }) { g.vehicles.Remove(v); Object.DestroyImmediate(v.gameObject); }
            }
            Object.DestroyImmediate(gr);
        }
        // ------------------------------------------------------------------ new guns and trick upgrades
        static void Arms(StringBuilder b)
        {
            b.AppendLine("NEW GUNS");
            var T = GameTuning.I; var gr = GameObject.CreatePrimitive(PrimitiveType.Cube); gr.transform.position = new Vector3(0, -900.5f, 0); gr.transform.localScale = new Vector3(500, 1, 500); Physics.SyncTransforms();
            Vehicle Gunner(int w) { var v = Car(new Vector3(0, -899.4f, 0), Quaternion.identity, true); v.Give(w, 1); v.current = w; v.charge[w] = v.MaxCharge(w); return v; }
            Vehicle Dummy(Vector3 p) { var r = Car(p, Quaternion.identity, false); r.maxHealth = r.health = 5000; return r; }
            void Clear() { foreach (var v in g.vehicles.ToArray()) if (v) Object.DestroyImmediate(v.gameObject); g.vehicles.Clear(); foreach (var h in TowHook.Live.ToArray()) if (h) Object.DestroyImmediate(h.gameObject); TowHook.Live.Clear(); }
            float clock = 10; void Fire(Vehicle v, float secs, System.Func<float, bool> held, System.Action<float> each = null) { const float dt = 1 / 60f; for (float e = 0; e < secs; e += dt) { Vehicle.TestClock = clock; v.Trigger(held(e)); v.TickFire(); each?.Invoke(e); clock += dt; } }
            Physics.SyncTransforms();
            // laser: damage per half second while held on one rival, then after slipping off for 0.4 s
            {
                var me = Gunner((int)WeaponId.Laser); var r = Dummy(new Vector3(0, -899.4f, 40)); Physics.SyncTransforms(); me.target = r; float last = r.health; var per = new System.Collections.Generic.List<string>(); float next = .5f;
                Fire(me, 3, e => true, e => { if (e >= next) { per.Add((last - r.health).ToString("0")); last = r.health; next += .5f; } });
                float hot = me.laserHeat; me.charge[(int)WeaponId.Laser] = me.MaxCharge((int)WeaponId.Laser); Fire(me, .3f, e => false);
                r.transform.position += Vector3.right * 30; Physics.SyncTransforms(); Fire(me, .4f, e => true); r.transform.position -= Vector3.right * 30; Physics.SyncTransforms(); last = r.health; Fire(me, .5f, e => true);
                b.AppendLine(string.Format("LASER on one rival 40 m away, damage per half second: {0} (x{1:0.0} at the end, cap x{2}); after slipping off for 0.4 s the next half second did {3:0} (heat reset to cold). Multiplier at 0/1/2.5/9 s: {4:0.00}/{5:0.00}/{6:0.00}/{7:0.00}, never NaN: {8}",
                    string.Join(", ", per), Vehicle.LaserRamp(hot), T.laserMaxMult, last - r.health, Vehicle.LaserRamp(0), Vehicle.LaserRamp(1), Vehicle.LaserRamp(2.5f), Vehicle.LaserRamp(9), !float.IsNaN(Vehicle.LaserRamp(float.MaxValue))));
                var crate = GameObject.CreatePrimitive(PrimitiveType.Cube); crate.transform.position = new Vector3(0, -898.5f, 20); crate.transform.localScale = Vector3.one * 3; var d = crate.AddComponent<Destructible>(); d.hp = 40; Prop.Loosen(crate, 50, PropKind.Box); Physics.SyncTransforms(); me.target = null; me.charge[(int)WeaponId.Laser] = 3; float t0 = clock; Fire(me, 3, e => d.hp > 0);
                b.AppendLine("LASER on a loose 3 m crate (40 hp) 20 m ahead: " + (d.hp <= 0 ? "burned through" : "still " + d.hp.ToString("0") + " hp") + " after " + (clock - t0).ToString("0.0") + " s"); Object.DestroyImmediate(crate); Clear();
            }
            // nose to nose: the muzzle reaches into the rival, and both guns must still hit it
            foreach (var gun in new[] { WeaponId.Laser, WeaponId.NailGun })
            {
                var b2 = new StringBuilder("POINT BLANK " + gun + ", damage in 1 s with the rival's middle"); foreach (float z in new[] { 2f, 3f, 4f, 5f, 6f }) { var me = Gunner((int)gun); var r = Dummy(new Vector3(0, -899.4f, z)); Physics.SyncTransforms(); me.target = r; Fire(me, 1, e => true); b2.Append(" " + z + " m: " + (r.maxHealth - r.health).ToString("0") + ","); Clear(); } b.AppendLine(b2.ToString());
            }
            // nail gun: two rivals in a line, a third behind them
            {
                var me = Gunner((int)WeaponId.NailGun); var a = Dummy(new Vector3(0, -899.4f, 25)); var c = Dummy(new Vector3(0, -899.4f, 33)); var e3 = Dummy(new Vector3(0, -899.4f, 41)); Physics.SyncTransforms(); me.target = a;
                Fire(me, 3, e => true); b.AppendLine(string.Format("NAIL GUN, three rivals in a line: first took {0:0}, second (through the first) {1:0}, third {2:0}; first car tire wear {3:0.00}", a.maxHealth - a.health, c.maxHealth - c.health, e3.maxHealth - e3.health, MaxWear(a))); Clear();
            }
            // tow hook: a rival 35 m away gets reeled in
            {
                var me = Gunner((int)WeaponId.TowHook); var r = Dummy(new Vector3(6, -899.4f, 35)); Physics.SyncTransforms(); me.target = r; float d0 = Vector3.Distance(me.transform.position, r.transform.position);
                Fire(me, .1f, e => e < .05f); var hook = TowHook.Live.Count > 0 ? TowHook.Live[0] : null; bool latched = hook && hook.Latched; float closest = d0;
                for (float t = 0; t < 2.2f && hook; t += Dt) { hook.Step(Dt); Step(Dt, me, r); closest = Mathf.Min(closest, Vector3.Distance(me.transform.position, r.transform.position)); }
                b.AppendLine(string.Format("TOW HOOK at a rival {0:0} m away: latched {1}, pulled it to {2:0.0} m, rival took {3:0} damage", d0, latched, closest, r.maxHealth - r.health)); Clear();
            }
            b.AppendLine("guns open from the start: " + Career.Unlocked((int)WeaponId.Laser) + "/" + Career.Unlocked((int)WeaponId.NailGun) + "/" + Career.Unlocked((int)WeaponId.TowHook) + ", stream guns (spray while held): laser " + T.weapons[(int)WeaponId.Laser].count + " shots, nail gun " + T.weapons[(int)WeaponId.NailGun].count + " (stream at " + T.streamShots + "+)");

            b.AppendLine("TRICK UPGRADES");
            Mods M(string id) { var m = new Mods(); System.Array.Find(Upgrade.All, u => u.id == id).apply(m); return m; }
            {   // spark grinder
                var me = Car(new Vector3(0, -899.4f, 0), Quaternion.identity, true, M("sparks")); var r = Dummy(new Vector3(0, -899.4f, -6)); Physics.SyncTransforms(); for (int i = 0; i < 25; i++) me.DriftSparks(2, Dt);
                b.AppendLine(string.Format("SPARK GRINDER: half a second of orange sparks did {0:0} to a rival right behind, set it burning {1}", r.maxHealth - r.health, (float)typeof(Vehicle).GetField("burn", F).GetValue(r) > 0)); Clear();
            }
            {   // boost loader
                var me = Gunner((int)WeaponId.Cannon); me.mods = M("loader"); me.charge[(int)WeaponId.Cannon] = 0; me.MiniTurbo(1); float c1 = me.charge[(int)WeaponId.Cannon]; me.MiniTurbo(3);
                b.AppendLine(string.Format("BOOST LOADER: a yellow mini-turbo put {0:0.00} of a charge back, a red one {1:0.00} more", c1, me.charge[(int)WeaponId.Cannon] - c1)); Clear();
            }
            {   // stunt credit
                var me = Car(new Vector3(0, -899.4f, 0), Quaternion.identity, true, M("stunt")); me.health = 50; me.car.turbo = 10; me.Trick(); b.AppendLine(string.Format("STUNT CREDIT: a flip landing took armor 50 -> {0:0}, turbo 10 -> {1:0}", me.health, me.car.turbo)); Clear();
            }
            {   // hang time, high ground, drift guard
                var air = Car(new Vector3(0, -880, 0), Quaternion.identity, true, M("hang")); var r = Dummy(new Vector3(0, -899.4f, 20)); Physics.SyncTransforms(); Step(.1f, air, r); float kAir = air.TrickDamage(r); air.transform.position = new Vector3(0, -899.3f, 0); Physics.SyncTransforms(); Step(.5f, air, r); float kGround = air.TrickDamage(r); Clear();
                var hi = Car(new Vector3(0, -895, 0), Quaternion.identity, true, M("high")); var low = Dummy(new Vector3(0, -899.4f, 15)); float kHigh = hi.TrickDamage(low), kLevel = hi.TrickDamage(hi); Clear();
                var dg = Car(new Vector3(0, -899.4f, 0), Quaternion.identity, true, M("drifts")); var dd = typeof(CarController).GetField("driftDir", F); float h0 = dg.health; dg.Damage(20, null, dg.Center, "Test"); float plain = h0 - dg.health; dd.SetValue(dg.car, 1f); h0 = dg.health; dg.Damage(20, null, dg.Center, "Test"); float drifting = h0 - dg.health; Clear();
                b.AppendLine(string.Format("HANG TIME: damage x{0:0.00} in the air, x{1:0.00} on the ground. HIGH GROUND: x{2:0.00} on a rival 4 m below, x{3:0.00} level. DRIFT GUARD: a 20 hit took {4:0} normally, {5:0} while drifting", kAir, kGround, kHigh, kLevel, plain, drifting));
            }
            Vehicle.TestClock = -1; Object.DestroyImmediate(gr);
        }
        static float MaxWear(Vehicle v) { float m = 0; var f = typeof(Vehicle).GetField("tires", F); if (f == null) return -1; foreach (var t in (System.Collections.IEnumerable)f.GetValue(v)) { var w = t.GetType().GetField("wear"); if (w != null) m = Mathf.Max(m, System.Convert.ToSingle(w.GetValue(t))); } return m; }
        // ------------------------------------------------------------------ admin panel arena overrides
        static void CheatArenas(StringBuilder b)
        {
            b.AppendLine("ADMIN PANEL ARENA OVERRIDES");
            foreach (var (bio, style, rig) in new[] { (0, 0, 0), (1, 4, 1), (2, 3, 2), (0, 4, -1) })
            {
                Cheats.Biome = bio; Cheats.Style = style; Cheats.Rig = rig; var a = Arena.Generate(bio, 555);
                b.AppendLine(string.Format("map {0}, style {1}, lights {2}: built {3}, lights \"{4}\", decks {5}, tallest ground {6:0.0} m", Arena.Names[bio], (GroundStyle)style, rig, a.name, a.rig.name, a.decks.Count, a.HillTop));
                Object.DestroyImmediate(a.gameObject);
            }
            Cheats.Biome = Cheats.Seed = Cheats.Style = Cheats.Rig = -1; var plain = Arena.Generate(0, 555); b.AppendLine("overrides cleared: default style again, decks " + plain.decks.Count + ", god mode off by default: " + !Cheats.God); Object.DestroyImmediate(plain.gameObject);
        }
    }
}
