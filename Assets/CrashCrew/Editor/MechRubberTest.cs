using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>
    /// Hunts the mech's rubberbanding: the real boss AI drives it (AIDriver.Tick + the walker, stepped by hand at 50 Hz) against a
    /// player parked far away, on a deck, close by, circling it, and while it is shot down into phase 2. Every step's movement is
    /// logged, and the report counts back-steps (moving against the previous step's direction), the biggest one, teleports,
    /// time spent reversing, steering flips and hops per minute. Writes DevBridge/mech_rubber.txt.
    /// Batch mode: Unity.exe -batchmode -projectPath . -executeMethod CrashCrew.EditorTools.MechRubberTest.Batch -quit
    /// </summary>
    public static class MechRubberTest
    {
        const float Dt = .02f; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        static readonly System.Reflection.MethodInfo Fixed = typeof(CarController).GetMethod("FixedUpdate", F);

        public static void Batch()
        {
            if (EditorBuildSettings.scenes.Length > 0) EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); // batch mode starts in an unsaved scene, which blocks additive test scenes
            var b = new StringBuilder(); b.AppendLine(Clips()); foreach (var s in new[] { 5, 11, 23 }) b.AppendLine(Run(s.ToString())).AppendLine();
            System.IO.Directory.CreateDirectory("DevBridge"); System.IO.File.WriteAllText("DevBridge/mech_rubber.txt", b.ToString());
        }

        /// <summary>Batch mode: the general mech test (walking, decks, stomp, phase 2, death) and its stills.</summary>
        public static void BatchMech()
        {
            AssetDatabase.ImportAsset("Assets/CrashCrew/Resources/Mech/Mech.fbx", ImportAssetOptions.ForceUpdate); BatchTree();
            if (EditorBuildSettings.scenes.Length > 0) EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path);
            MechTest.Run("5"); Batch();
        }

        public static string Run(string a)
        {
            int seed = int.TryParse(a, out int s0) ? s0 : 5; var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var oldI = GameManager.I; bool log = Debug.unityLogger.logEnabled;
            try
            {
                Random.InitState(seed); Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup(); var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g;
                g.arena = Arena.Generate(2, seed); g.run = new RunState { seed = 99, act = 2 }; g.phase = GameManager.Phase.Fight; var T = GameTuning.I; Physics.SyncTransforms(); Debug.unityLogger.logEnabled = false;
                var nav = g.arena.nav; var start = nav.Nearest(g.arena.playerStart);
                g.player = Vehicle.Spawn(T.vehicles[0], GameTuning.Paints[0], start + Vector3.up * .6f, Quaternion.identity, "YOU", true, new Mods(), 1e6f, 0); g.vehicles.Add(g.player);
                b.AppendLine("arena " + seed + "  (20 s each, 50 steps/s; back-step = moved against the previous step's direction by more than 2 cm)");
                b.AppendLine(string.Format("{0,-26}{1,10}{2,12}{3,10}{4,11}{5,12}{6,10}{7,12}{8,10}{9,14}{10,12}", "scenario", "back-steps", "max back", "teleports", "reversing", "steer flips", "hops/min", "start→end", "anim swaps", "model snaps", "max snap"));

                void Scenario(string name, System.Func<Vehicle, Vector3> place, System.Action<Vehicle, float> each = null)
                {
                    var at = nav.Nearest(start + new Vector3(10, 0, 10));
                    var m = Vehicle.Spawn(MechBoss.Def, GameTuning.Paints[8], at + Vector3.up * 2, Quaternion.identity, EnemyKind.BossName[3], false, new Mods { speed = 1.12f }, 2300, 1); m.boss = true; foreach (int w in new[] { 5, 4, 3 }) m.Give(w, 1);
                    var wk = m.gameObject.AddComponent<MechWalker>(); wk.Setup(m); g.vehicles.Add(m);
                    var ai = m.gameObject.AddComponent<AIDriver>(); ai.Init(m, new EnemyKind { name = "Boss", near = 15, gun = true }); ai.fireDelay = 1.3f;
                    var p = place(m); g.player.car.Teleport(p + Vector3.up * .6f, Quaternion.identity); Physics.SyncTransforms();
                    float d0 = Flat(m.transform.position - g.player.transform.position);
                    // what you see: the model's hips, posed by the run cycle the walker picked, as the game would draw them
                    var model = m.rig.body.Find("Mech").gameObject; var anim = model.GetComponent<Animation>(); Transform hipB = null; foreach (var tr in model.GetComponentsInChildren<Transform>()) if (tr.name == "Hips") hipB = tr;
                    float clipT = 0; Vector3 lastHip = hipB.position; int snaps = 0; float maxSnap = 0; var late = typeof(MechWalker).GetMethod("LateUpdate", F);
                    Vector3 last = m.transform.position, lastD = Vector3.zero; int back = 0, tele = 0, flips = 0, swaps = 0, hops0 = wk.Hops; float maxBack = 0, rev = 0, lastSteer = 0; string st = wk.State; var worst = "";
                    for (float t = 0; t < 20; t += Dt)
                    {
                        each?.Invoke(m, t); ai.Tick(Dt); Fixed.Invoke(m.car, null); Physics.Simulate(Dt); wk.Animate(); if (wk.State != st) { swaps++; st = wk.State; }
                        var pos = m.transform.position; var d = pos - last; d.y = 0; last = pos;
                        var stt = anim[wk.State]; clipT += Dt * (stt != null ? stt.speed : 1); var clip = anim.GetClip(wk.State); if (clip) clip.SampleAnimation(model, clipT % clip.length); late.Invoke(wk, null);
                        var hp = hipB.position - lastHip; hp.y = 0; lastHip = hipB.position; var dir = d.sqrMagnitude > 1e-6f ? d.normalized : m.transform.forward; float snap = Mathf.Max(-Vector3.Dot(hp, dir), (hp - d).magnitude - 0.35f); if (snap > .05f) { snaps++; maxSnap = Mathf.Max(maxSnap, snap); }
                        if (d.magnitude > 2 && !wk.Hopping) tele++;
                        if (lastD.sqrMagnitude > 1e-6f) { float bk = -Vector3.Dot(d, lastD.normalized); if (bk > .02f) { back++; if (bk > maxBack) { maxBack = bk; worst = string.Format("t={0:0.00} throttle {1:0.00} steer {2:0.00} hop {3}", t, m.car.cmd.throttle, m.car.cmd.steer, wk.Hopping); } } }
                        if (d.sqrMagnitude > 1e-6f) lastD = d;
                        if (m.car.cmd.throttle < -.05f) rev += Dt; if (Mathf.Abs(m.car.cmd.steer) > .3f && Mathf.Sign(m.car.cmd.steer) != Mathf.Sign(lastSteer) && Mathf.Abs(lastSteer) > .3f) flips++; if (Mathf.Abs(m.car.cmd.steer) > .3f) lastSteer = m.car.cmd.steer;
                    }
                    b.AppendLine(string.Format("{0,-26}{1,10}{2,10:0.00} m{3,10}{4,10:0}%{5,12}{6,10:0.0}{7,12}{8,10}{9,14}{10,10:0.00} m", name, back, maxBack, tele, rev / 20 * 100, flips, (wk.Hops - hops0) * 3f, d0.ToString("0") + "→" + Flat(m.transform.position - g.player.transform.position).ToString("0") + " m", swaps, snaps, maxSnap));
                    if (maxBack > .05f) b.AppendLine("    worst back-step " + worst);
                    g.vehicles.Remove(m); Object.DestroyImmediate(m.gameObject); Physics.SyncTransforms();
                }

                Scenario("player far, open ground", m => FarthestOpen(nav, m.transform.position, 45));
                if (g.arena.decks.Count > 0) { var d = g.arena.decks[0]; Scenario("player up on a deck", m => new Vector3(d.c.x, d.h, d.c.y)); }
                Scenario("player close (10 m)", m => nav.Nearest(m.transform.position + new Vector3(7, 0, 7)));
                Vector3 c0 = Vector3.zero; Scenario("player circling at 12 m/s", m => { c0 = m.transform.position; return c0 + new Vector3(25, 0, 0); },
                    (m, t) => { var pb = g.player.car.Body; float ang = t * 12 / 25; var q = c0 + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 25; q.y = Gnd(q); pb.position = q + Vector3.up * .6f; pb.linearVelocity = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang)) * 12; g.player.transform.position = pb.position; });
                Scenario("shot into phase 2 at 4 s", m => FarthestOpen(nav, m.transform.position, 35),
                    (m, t) => { if (t > 4 && t < 4 + Dt * 1.5f) { m.Damage(m.maxHealth * .52f, g.player, m.Center, "Test"); typeof(MechWalker).GetMethod("Update", F).Invoke(m.GetComponent<MechWalker>(), null); } });
            }
            catch (System.Exception e) { b.AppendLine("EXC " + e); }
            finally
            {
                Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); GameManager.I = oldI;
                SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true);
            }
            string res = b.ToString(); System.IO.Directory.CreateDirectory("DevBridge"); System.IO.File.WriteAllText("DevBridge/mech_rubber_" + seed + ".txt", res); return res;
        }

        /// <summary>Measures each run cycle: how far the hips drift (root motion) and how fast the planted foot slides back, which is the walking speed the clip was animated for.</summary>
        public static void BatchTree()
        {
            var go = Resources.Load<GameObject>("Mech/Mech"); var b = new StringBuilder();
            void Walk(Transform t, string ind) { b.AppendLine(ind + t.name + "  lp " + t.localPosition.ToString("0.00") + " lr " + t.localEulerAngles.ToString("0") + " ls " + t.localScale.ToString("0.00")); foreach (Transform c in t) Walk(c, ind + "  "); }
            Walk(go.transform, ""); foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { b.AppendLine("SMR " + smr.name + " root " + (smr.rootBone ? smr.rootBone.name : "-") + " bones: " + string.Join(", ", System.Linq.Enumerable.Select(smr.bones, x => x ? x.name : "null"))); }
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true)) b.AppendLine("MR " + mr.name + " parent " + mr.transform.parent.name);
            var anim = go.GetComponent<Animation>(); foreach (AnimationState st in anim) foreach (var bind in AnimationUtility.GetCurveBindings(st.clip)) if (bind.propertyName.Contains("LocalPosition")) { var cv = AnimationUtility.GetEditorCurve(st.clip, bind); float lo = 1e9f, hi = -1e9f; foreach (var k in cv.keys) { lo = Mathf.Min(lo, k.value); hi = Mathf.Max(hi, k.value); } if (hi - lo > 1e-4f) b.AppendLine(st.clip.name + " curve " + bind.path + " " + bind.propertyName + " range " + (hi - lo).ToString("0.0000") + " first " + cv.keys[0].value.ToString("0.0000") + " last " + cv.keys[cv.length - 1].value.ToString("0.0000") + " keys " + cv.length); }
            System.IO.File.WriteAllText("DevBridge/mech_tree.txt", b.ToString());
        }

        public static string Clips()
        {
            var b = new StringBuilder(); var go = Object.Instantiate(Resources.Load<GameObject>("Mech/Mech")); go.transform.localScale = Vector3.one * MechBoss.Scale; var anim = go.GetComponent<Animation>();
            Transform Bone(string n) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            var hips = Bone("Hips"); var fl = Bone("Foot.L"); var fr = Bone("Foot.R"); b.AppendLine("animation: animatePhysics " + anim.animatePhysics + ", culling " + anim.cullingType);
            foreach (AnimationState st in anim)
            {
                var c = st.clip; int N = 40; Vector3 h0 = Vector3.zero, hmin = Vector3.one * 1e9f, hmax = -Vector3.one * 1e9f; float slideBest = 0, lowL = 1e9f, lowR = 1e9f; var sb = new StringBuilder();
                Vector3 pl = Vector3.zero, pr = Vector3.zero;
                for (int i = 0; i <= N; i++)
                {
                    float t = c.length * i / N; c.SampleAnimation(go, t); var h = hips.position; if (i == 0) h0 = h; hmin = Vector3.Min(hmin, h); hmax = Vector3.Max(hmax, h);
                    var L = fl.position; var R = fr.position; lowL = Mathf.Min(lowL, L.y); lowR = Mathf.Min(lowR, R.y);
                    if (i > 0) { float dl = (L - pl).magnitude / (c.length / N), dr = (R - pr).magnitude / (c.length / N); if (L.y < lowL + .15f) slideBest = Mathf.Max(slideBest, 0); if (L.y <= R.y) sb.Append((L - pl).z / (c.length / N) >= 0 ? "+" : "-").Append(Mathf.Abs((L - pl).z / (c.length / N)).ToString("0.0")).Append(" "); else sb.Append((R - pr).z / (c.length / N) >= 0 ? "+" : "-").Append(Mathf.Abs((R - pr).z / (c.length / N)).ToString("0.0")).Append(" "); }
                    pl = L; pr = R;
                }
                c.SampleAnimation(go, 0); var e0 = hips.position; c.SampleAnimation(go, c.length); var e1 = hips.position;
                b.AppendLine(string.Format("{0} ({1:0.00} s, wrap {2}): hips range x {3:0.00} y {4:0.00} z {5:0.00} m, start→end drift {6}", c.name, c.length, c.wrapMode, hmax.x - hmin.x, hmax.y - hmin.y, hmax.z - hmin.z, (e1 - e0).ToString("0.00")));
                b.AppendLine("   lower foot z-speed (m/s) per sample: " + sb);
            }
            Object.DestroyImmediate(go); return b.ToString();
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        static float Gnd(Vector3 p) { return Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var h, 80, Layers.World, QueryTriggerInteraction.Ignore) ? h.point.y : p.y; }
        static Vector3 FarthestOpen(NavGrid nav, Vector3 from, float want)
        {
            Vector3 best = from; float bd = 1e9f; for (int i = 0; i < 300; i++) { var q = nav.Random(); float d = Mathf.Abs(Flat(q - from) - want); if (d < bd) { bd = d; best = q; } } return best;
        }
    }
}
