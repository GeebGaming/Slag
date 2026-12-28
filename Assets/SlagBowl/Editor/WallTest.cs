using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Hand-stepped checks (no Play mode) of the curved side walls, getting back on the wheels, and the push of the double jump. Dev bridge: call SlagBowl.EditorTools.WallTest.Run x</summary>
    public static class WallTest
    {
        const float Dt = .02f, Half = 120; const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        static readonly System.Reflection.MethodInfo Fixed = typeof(CarController).GetMethod("FixedUpdate", F);
        static void Step(CarController car, DriveCommand c) { car.cmd = c; Fixed.Invoke(car, null); Physics.Simulate(Dt); }
        static CarController Spawn(int id, Vector3 p, Quaternion q, Vector3 v) { var T = GameTuning.I; var o = Vehicle.Spawn(T.vehicles[id], Color.red, p, q, "TEST", true, new Mods(), 300, 0); Physics.SyncTransforms(); if (v != Vector3.zero) { for (int i = 0; i < 25; i++) Step(o.car, new DriveCommand()); o.car.Body.linearVelocity = v; } return o.car; }

        class Runner : MonoBehaviour { }
        /// <summary>Play mode, in a fight: drives the player up the nearest wall with the real camera, takes pictures (DevBridge/wall_live_(n).png), then rolls the car on its roof and presses jump.</summary>
        public static string Live() { var go = new GameObject("WallTest"); go.AddComponent<Runner>().StartCoroutine(Go(go)); return "running"; }
        static System.Collections.IEnumerator Go(GameObject me)
        {
            var G = GameManager.I; float w0 = Time.realtimeSinceStartup; while (G.phase != GameManager.Phase.Fight && Time.realtimeSinceStartup - w0 < 12) yield return null; var p = G.player; Object.Destroy(p.GetComponent<PlayerDriver>()); foreach (var v in G.vehicles) if (v && !v.isPlayer) { var ai = v.GetComponent<AIDriver>(); if (ai) ai.enabled = false; v.fireMg = false; v.car.cmd = default; }
            p.health = p.maxHealth = 1e5f; var log = new StringBuilder("WALLLIVE"); float half = G.arena.half; int shot = 0;
            foreach (float ang in new[] { 0f, 50f })
            {   // the clearest run-up along the north wall
                var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward; var from = Vector3.zero; float bd = -1; for (float x = -half * .7f; x < half * .7f; x += 8) { var e = new Vector3(x, 0, half - 34); e.y = G.arena.Ground(e.x, e.z) + 1; if (Physics.CheckSphere(e + Vector3.up * 1.6f, 2.2f)) continue; float free = Physics.SphereCast(e + Vector3.up * 1.2f, 1.6f, dir, out var h, 80, Layers.World, QueryTriggerInteraction.Ignore) ? h.distance : 80; if (free > bd) { bd = free; from = e; } }
                p.car.Teleport(from, Quaternion.LookRotation(dir)); yield return new WaitForSeconds(.6f); p.car.Body.linearVelocity = dir * 30; p.car.cmd = new DriveCommand { throttle = 1 }; float top = 0, tipped = 0, t0 = Time.time, next = .7f; bool prompt = false;
                while (Time.time - t0 < 5) { float t = Time.time - t0; p.car.cmd = new DriveCommand { throttle = t < 1.6f ? 1 : 0 }; top = Mathf.Max(top, p.transform.position.y - from.y); prompt |= p.car.Rolled; if (!p.car.Grounded && p.transform.up.y < .35f) tipped += Time.deltaTime; if (t > next && shot % 4 < 4 && next < 3) { next += .6f; ScreenCapture.CaptureScreenshot("DevBridge/wall_live_" + shot++ + ".png"); } yield return null; }
                log.Append("\n  wall at " + ang + " deg: up to " + top.ToString("0.0") + " m, tipped in the air " + tipped.ToString("0.0") + " s, rolled over shown " + prompt + ", ends upright " + (p.transform.up.y > .8f) + " at " + p.car.Body.linearVelocity.magnitude.ToString("0") + " m/s");
            }
            var mid = G.arena.nav.Nearest(p.transform.position + (Vector3.zero - p.transform.position).normalized * 50); p.car.Teleport(mid + Vector3.up * 2.4f, Quaternion.Euler(0, 0, 180)); p.car.Body.linearVelocity = Vector3.forward * 14; p.car.cmd = default; float s0 = Time.time, offer = -1, done = -1; while (Time.time - s0 < 4 && done < 0) { if (p.car.Rolled && offer < 0) offer = Time.time - s0; p.car.cmd = new DriveCommand { jump = offer >= 0 }; if (offer >= 0 && p.car.Grounded && p.transform.up.y > .9f) done = Time.time - s0; yield return null; }
            log.Append("\n  roof slide at 14 m/s: button works after " + offer.ToString("0.00") + " s, driving after " + done.ToString("0.00") + " s"); Debug.Log(log.ToString()); Object.Destroy(me);
        }

        public static string Run(string unused)
        {
            var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime; var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup();
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(600, 1, 600);
                var ar = new GameObject("Arena").AddComponent<Arena>(); typeof(Arena).GetField("half", F).SetValue(ar, Half); typeof(Arena).GetMethod("Bank", F).Invoke(ar, null);
                for (int i = 0; i < 4; i++) { var g = new GameObject("Blocker") { layer = Layers.Blocker }; var q = Quaternion.Euler(0, i * 90, 0); g.transform.SetPositionAndRotation(q * new Vector3(0, 30, Half + 1.5f), q); g.AddComponent<BoxCollider>().size = new Vector3(Half * 2 + 10, 60, 3); }
                Physics.SyncTransforms(); int runs = 0, over = 0, prompt = 0, late = 0; float worst = 0, sumRec = 0; var detail = new StringBuilder();
                foreach (int id in new[] { 0, 2, 5 }) foreach (bool corner in new[] { false, true }) foreach (float sp in new[] { 12f, 20f, 30f, 42f }) foreach (float ang in new[] { 0f, 35f, 65f }) foreach (float gas in new[] { 0f, 1f })
                {
                    var dir = Quaternion.Euler(0, (corner ? 45 : 0) + ang, 0) * Vector3.forward; var aim = corner ? new Vector3(94, 0, 94) : new Vector3(0, 0, Half - 10); var car = Spawn(id, aim - dir * 14 + Vector3.up * .6f, Quaternion.LookRotation(dir), dir * sp);
                    float top = 0, down = 0, longest = 0, off = -1, rec = 0; bool asked = false; int n = 0; for (; n < 400; n++)
                    {
                        Step(car, new DriveCommand { throttle = n < 120 ? gas : 0 }); float y = car.transform.position.y, uy = car.transform.up.y; top = Mathf.Max(top, y); if (car.Rolled) asked = true;
                        if (!car.Grounded && uy < .35f) { down += Dt; longest = Mathf.Max(longest, down); } else down = 0;
                    }
                    bool bad = car.transform.up.y < .6f && car.Body.linearVelocity.magnitude < 6; runs++; if (bad) over++; if (asked) prompt++; if (longest > .8f) late++; worst = Mathf.Max(worst, longest); sumRec += longest;
                    if (bad || asked || longest > .8f || ang == 0 && gas == 1 && id == 0) detail.Append(string.Format("\n  car {0} {1} {2:0} m/s at {3:0} deg gas {4}: up to {5:0.0} m, off its wheels {6:0.0} s, prompt {7}, ends up.y {8:0.0} v {9:0}", id, corner ? "corner" : "wall", sp, ang, gas, top, longest, asked ? "yes" : "no", car.transform.up.y, car.Body.linearVelocity.magnitude)); Object.DestroyImmediate(car.gameObject);
                }
                b.Append("WALLS " + runs + " runs: ended on side or roof " + over + ", 'rolled over' shown " + prompt + ", off its wheels and tipped over .8 s: " + late + ", longest " + worst.ToString("0.0") + " s, average " + (sumRec / runs).ToString("0.00") + " s");
                foreach (int id in new[] { 0, 2, 5 }) foreach (float roll in new[] { 180f, 95f }) foreach (float sp in new[] { 0f, 16f })
                {   // on the roof or side, still or sliding: how soon the button works, and how long until driving again
                    var car = Spawn(id, new Vector3(0, 2.2f, -40), Quaternion.Euler(0, 0, roll), Vector3.zero); for (int i = 0; i < 4; i++) Step(car, new DriveCommand()); car.Body.linearVelocity = new Vector3(0, -4, sp); float t = 0, offer = -1, up = -1, touch = -1; float hy = car.transform.position.y;
                    for (; t < 9; t += Dt) { if (touch < 0 && car.Body.linearVelocity.y > -1.5f) touch = t; bool can = car.Rolled; if (can && offer < 0) offer = t; Step(car, new DriveCommand { jump = can }); if (offer >= 0 && car.Grounded && car.transform.up.y > .9f) { up = t; break; } if (car.Grounded && car.transform.up.y > .9f) { up = t; break; } }
                    b.Append(string.Format("\n  FLIP car {0} {1} sliding {2:0} m/s: landed {3:0.00} s, button works {4:0.00} s, driving {5:0.00} s", id, roll > 100 ? "roof" : "side", sp, touch, offer, up)); Object.DestroyImmediate(car.gameObject);
                }
                foreach (var (f, s, name) in new[] { (0f, 0f, "no stick"), (1f, 0f, "forward"), (-1f, 0f, "back"), (0f, 1f, "right"), (1f, 1f, "forward right") }) foreach (float sp in new[] { 0f, 20f, 36f })
                {
                    var car = Spawn(0, new Vector3(0, .6f, -100), Quaternion.identity, Vector3.forward * Mathf.Max(sp, .01f)); Step(car, new DriveCommand { jump = true }); for (int i = 0; i < 10; i++) Step(car, new DriveCommand()); var v0 = car.Body.linearVelocity; Step(car, new DriveCommand { jump = true, throttle = f, steer = s }); var v1 = car.Body.linearVelocity; float air = 0; float top = 0; while (!car.Grounded && air < 4) { Step(car, new DriveCommand()); air += Dt; top = Mathf.Max(top, car.transform.position.y); } float tilt = Vector3.Angle(car.transform.up, Vector3.up); for (int i = 0; i < 15; i++) Step(car, new DriveCommand { throttle = 1 });
                    b.Append(string.Format("\n  JUMP {0} at {1:0}: push forward {2:+0.0;-0.0;0}, sideways {3:+0.0;-0.0;0} m/s, height {4:0.0}, air {5:0.0} s, lands {6:0} deg off, speed after {7:0}", name, sp, v1.z - v0.z, v1.x - v0.x, top, air, tilt, car.Body.linearVelocity.magnitude)); Object.DestroyImmediate(car.gameObject);
                }
                b.Append("\nWALL DETAIL" + detail);
            }
            catch (System.Exception e) { b.Append(" EXC " + e); }
            finally { Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            System.IO.File.WriteAllText("DevBridge/wall_test.txt", b.ToString()); return "written";
        }
    }
}
