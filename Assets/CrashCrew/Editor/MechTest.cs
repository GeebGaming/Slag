using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>
    /// Checks the boss mech without Play mode: walking, turning, which run cycle it picks, ground following, walking up decks and
    /// hopping over what blocks it, that it can't be shoved, the phase-2 arm loss, where its guns fire from, and the collapse on death.
    /// Then renders stills to DevBridge/mech_sheet_raw.jpg. Dev bridge: call CrashCrew.EditorTools.MechTest.Run seed
    /// </summary>
    public static class MechTest
    {
        const float Dt = .02f; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        static readonly System.Reflection.MethodInfo Fixed = typeof(CarController).GetMethod("FixedUpdate", F);
        [MenuItem("Crash Crew/Test Mech Boss")] static void Menu() { Debug.Log(Run("5")); }

        public static string Run(string a)
        {
            int seed = int.TryParse(a, out int s) ? s : 5; var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime; bool fog = RenderSettings.fog;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var oldI = GameManager.I;
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup(); var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g;
                g.arena = Arena.Generate(2, seed); g.run = new RunState { seed = 99, act = 2 }; g.phase = GameManager.Phase.Fight; var T = GameTuning.I; Physics.SyncTransforms();
                var start = g.arena.nav.Nearest(g.arena.playerStart);
                g.player = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], start + Vector3.up * .6f, Quaternion.identity, "YOU", true, new Mods(), 4000, 0); g.vehicles.Add(g.player);
                Vehicle Mech(Vector3 at) { var m = Vehicle.Spawn(MechBoss.Def, GameTuning.Paints[8], at + Vector3.up * 2, Quaternion.identity, EnemyKind.BossName[3], false, new Mods { speed = 1.12f }, 2300, 1); m.boss = true; foreach (int w in new[] { 5, 4, 3 }) m.Give(w, 1); m.gameObject.AddComponent<MechWalker>().Setup(m); g.vehicles.Add(m); Physics.SyncTransforms(); return m; }
                void Step(Vehicle m, DriveCommand c, float sec) { for (float t = 0; t < sec - 1e-4f; t += Dt) { m.car.cmd = c; Fixed.Invoke(m.car, null); Physics.Simulate(Dt); m.GetComponent<MechWalker>().Animate(); } }
                float Flat(Vector3 p, Vector3 q) { p.y = q.y = 0; return Vector3.Distance(p, q); }

                // 1. on open ground: walk, back up, turn on the spot each way, stand
                var flat = g.arena.nav.Nearest(start + new Vector3(30, 0, 30)); var mech = Mech(flat); var wk = mech.GetComponent<MechWalker>(); Step(mech, new DriveCommand(), 1);
                float y0 = mech.transform.position.y; var p0 = mech.transform.position; Step(mech, new DriveCommand { throttle = 1 }, 2.5f);
                b.AppendLine(string.Format("walk 2.5 s: moved {0:0.0} m, speed {1:0.0} m/s, cycle '{2}', grounded {3}, feet {4:0.00} m off the ground", Flat(p0, mech.transform.position), mech.car.ForwardSpeed, wk.State, mech.car.Grounded, mech.transform.position.y - Gnd(mech.transform.position)));
                Step(mech, new DriveCommand { throttle = 1, turbo = true }, 1.5f); b.AppendLine(string.Format("charging (turbo): {0:0.0} m/s", mech.car.ForwardSpeed));
                foreach (var (name, c) in new[] { ("back up", new DriveCommand { throttle = -1 }), ("turn right on the spot", new DriveCommand { steer = 1 }), ("turn left on the spot", new DriveCommand { steer = -1 }), ("let go", new DriveCommand()) })
                { float yaw = mech.transform.eulerAngles.y; Step(mech, c, 1.2f); b.AppendLine(string.Format("{0}: cycle '{1}', turned {2:0} deg, speed {3:0.0}", name, wk.State, Mathf.DeltaAngle(yaw, mech.transform.eulerAngles.y), mech.car.ForwardSpeed)); }
                // can't be shoved: a big sideways kick, as from a rammer or an explosion
                var before = mech.transform.position; mech.car.Body.AddForce(mech.transform.right * 25, ForceMode.VelocityChange); Step(mech, new DriveCommand(), .5f);
                b.AppendLine(string.Format("hit sideways with a 25 m/s shove: moved {0:0.00} m, still upright (up.y {1:0.00})", Flat(before, mech.transform.position), mech.transform.up.y));

                foreach (var t in mech.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Gun ")) { var rr = t.GetComponentInChildren<Renderer>(true); b.AppendLine(string.Format("{0}: local {1} scale {2} renderer {3} on {4} bounds {5} active {6}", t.name, mech.transform.InverseTransformPoint(t.position).ToString("0.0"), t.lossyScale.ToString("0.000"), rr ? rr.name : "none", rr && rr.enabled, rr ? rr.bounds.size.ToString("0.0") : "-", t.gameObject.activeInHierarchy)); }
                // where the guns fire from: the muzzle of each mounted weapon against its gun on the arm
                foreach (int w in new[] { 4, 3, 5 })
                {
                    mech.Select(w); var rig = (WeaponRig)typeof(Vehicle).GetField("weapon", F).GetValue(mech); var gun = mech.rig.mounts[(WeaponId)w];
                    b.AppendLine(string.Format("{0}: fires from {1:0.0} m off its gun, {2:0.0} m up, turret meshes hidden {3}", T.weapons[w].name, Vector3.Distance(rig.Muzzle(0), gun.position), rig.Muzzle(0).y - mech.transform.position.y, System.Linq.Enumerable.All(rig.root.GetComponentsInChildren<Renderer>(true), r => !r.enabled)));
                }

                // 2. across the arena: walk to every deck top and some open spots, steering straight at them, stepping, climbing ramps or hopping
                b.AppendLine(); b.AppendLine("arena " + seed + ": " + g.arena.decks.Count + " decks");
                var goals = new System.Collections.Generic.List<(string, Vector3)>(); foreach (var d in g.arena.decks) goals.Add(("deck top h" + d.h.ToString("0.0"), new Vector3(d.c.x, d.h, d.c.y)));
                for (int i = 0; i < 4; i++) goals.Add(("open ground", g.arena.nav.Random()));
                int reached = 0, hops0 = wk.Hops; float worst = 0;
                foreach (var (label, goal) in goals)
                {
                    wk.HopAim = goal; float t = 0, stuckT = 0; var last = mech.transform.position; int hops = wk.Hops; bool ok = false; float maxStill = 0;
                    while (t < 30)
                    {
                        var to = goal - mech.transform.position; to.y = 0; if (to.magnitude < 7) { ok = true; break; }
                        float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(mech.transform.forward, Vector3.up), to, Vector3.up);
                        Step(mech, new DriveCommand { throttle = Mathf.Abs(ang) < 60 ? 1 : .15f, steer = Mathf.Clamp(ang / 30, -1, 1) }, .1f); t += .1f;
                        if (Flat(last, mech.transform.position) < .1f && !wk.Hopping) stuckT += .1f; else { maxStill = Mathf.Max(maxStill, stuckT); stuckT = 0; } last = mech.transform.position;
                    }
                    maxStill = Mathf.Max(maxStill, stuckT); worst = Mathf.Max(worst, maxStill); if (ok) reached++;
                    b.AppendLine(string.Format("  {0}: {1} in {2:0.0} s, hops {3}, longest stand-still {4:0.0} s, ended {5:0.0} m above ground level", label, ok ? "reached" : "NOT reached", t, wk.Hops - hops, maxStill, mech.transform.position.y - goal.y) + (ok ? "" : "  [at " + mech.transform.position.ToString("0") + " goal " + goal.ToString("0") + ", " + wk.Why + ", speed " + mech.car.ForwardSpeed.ToString("0.0") + "]"));
                }
                b.AppendLine(string.Format("reached {0} of {1}, {2} hops in all, longest stand-still {3:0.0} s", reached, goals.Count, wk.Hops - hops0, worst));

                wk.HopAim = null;
                // 3. the stomp: a hop that lands next to the player
                g.player.car.Teleport(mech.transform.position + mech.transform.forward * 22, Quaternion.identity); ClearShield(g.player); Physics.SyncTransforms(); float hp = g.player.health;
                wk.Hop(); Step(mech, new DriveCommand(), MechWalker.HopTime + .2f); b.AppendLine(string.Format("hop toward the player: landed {0:0.0} m from them, player lost {1:0} hp to the stomp", Flat(mech.transform.position, g.player.transform.position), hp - g.player.health));

                Stills(g, mech, wk, false);
                // 4. phase 2 at half health
                ClearShield(mech); mech.Damage(mech.maxHealth * .52f, g.player, mech.Center, "Test"); typeof(MechWalker).GetMethod("Update", F).Invoke(wk, null);
                b.AppendLine(string.Format("at {0:0}% health: arm lost {1}, homing rack level {2}, now using {3}", 100 * mech.health / mech.maxHealth, wk.ArmLost, mech.level[5], mech.current >= 0 ? T.weapons[mech.current].name : "-"));

                Stills(g, mech, wk, true);

                // 5. death: it stops and falls over
                mech.Damage(1e6f, g.player, mech.Center, "Test"); for (int i = 0; i < 200; i++) Physics.Simulate(Dt);
                b.AppendLine(string.Format("wrecked: walker off {0}, toppled to up.y {1:0.00}", !mech.car.enabled, mech.transform.up.y));
            }
            catch (System.Exception e) { b.AppendLine("EXC " + e); }
            finally
            {
                Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); GameManager.I = oldI;
                SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true);
            }
            string res = b.ToString(); System.IO.Directory.CreateDirectory("DevBridge"); System.IO.File.WriteAllText("DevBridge/mech_test.txt", res); return res;
        }
        static void ClearShield(Vehicle v) { var f = typeof(Vehicle).GetField("shield", F); if (f != null) f.SetValue(v, 0f); }
        static float Gnd(Vector3 p) { return Physics.Raycast(p + Vector3.up * 2.6f, Vector3.down, out var h, 60, Layers.World, QueryTriggerInteraction.Ignore) ? h.point.y : 0; }

        static Texture2D sheet;
        static void Stills(GameManager g, Vehicle mech, MechWalker wk, bool phase2)
        {
            const int W = 960, H = 540; if (!phase2) sheet = new Texture2D(W * 3, H, TextureFormat.RGB24, false);
            var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = g.arena.rig.Grade();
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 900; cam.nearClipPlane = .2f; cam.fieldOfView = 50; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            var model = mech.rig.body.Find("Mech").gameObject; var anim = model.GetComponent<Animation>();
            void Pose(string clip, float t) { var c = anim.GetClip(clip); if (c) c.SampleAnimation(model, t); foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.sharedMesh.RecalculateBounds(); typeof(MechWalker).GetMethod("LateUpdate", F).Invoke(wk, null); }
            void Shot(int k, Vector3 eye, Vector3 at) { cam.transform.position = eye; cam.transform.LookAt(at); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), k * W, 0); RenderTexture.active = null; cam.targetTexture = null; rt.Release(); }
            // somewhere open, so nothing stands between the camera and the mech
            Vector3 spot = mech.transform.position; float best = -1; if (!phase2) {
            for (int i = 0; i < 400; i++)
            {   // open sky above, then as much room around as possible
                var q = g.arena.nav.Random(); if (Physics.Raycast(q + Vector3.up, Vector3.up, 100, Layers.World, QueryTriggerInteraction.Ignore)) continue; float clear = 0;
                for (float rad = 2; rad < 40; rad += 2) { if (Physics.CheckSphere(q + Vector3.up * (rad + 1.5f), rad, Layers.World, QueryTriggerInteraction.Ignore)) break; clear = rad; }
                if (clear > best) { best = clear; spot = q; }
            }
            spot.y = Gnd(spot + Vector3.up * 40); mech.car.Body.isKinematic = true; mech.transform.position = spot; mech.car.Body.position = spot; Physics.SyncTransforms(); }
            var m = mech.transform; var f = Vector3.ProjectOnPlane(m.forward, Vector3.up).normalized; var r = Vector3.Cross(Vector3.up, f);
            if (!phase2)
            {   // the player's car parked by its feet for scale, then mid-stride
                g.player.car.Teleport(m.position + f * 7 + r * 4.5f, Quaternion.LookRotation(-f + r * .4f)); g.player.gameObject.SetActive(true); Physics.SyncTransforms();
                Pose(MechWalker.Stand, 0); Shot(0, m.position + f * 19 + r * 10 + Vector3.up * 3.5f, m.position + f * 3 + Vector3.up * 3.2f);
                Pose(MechWalker.Fwd, .3f); Shot(1, m.position + f * 13 - r * 13 + Vector3.up * 2.2f, m.position + Vector3.up * 3.6f); return;
            }
            // phase 2: the left arm gun is gone and the stump smokes
            g.player.gameObject.SetActive(false); Pose(MechWalker.Fwd, .65f); for (int i = 0; i < 40; i++) typeof(MechWalker).GetMethod("Update", F).Invoke(wk, null);
            Shot(2, m.position + f * 13 - r * 12 + Vector3.up * 8, m.position + Vector3.up * 4.6f);
            sheet.Apply(); System.IO.File.WriteAllBytes("DevBridge/mech_sheet_raw.jpg", sheet.EncodeToJPG(88)); Object.DestroyImmediate(sheet); g.player.gameObject.SetActive(true);
        }
    }
}
