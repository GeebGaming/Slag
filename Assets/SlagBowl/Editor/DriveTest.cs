using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>
    /// Editor-only check of the drift, mini-turbo chain, double jump and flips. Steps the car physics by hand in a
    /// throwaway scene on flat ground, so it never needs Play mode. Menu: Slag Bowl/Test Drift and Flips, or the dev bridge:
    /// call SlagBowl.EditorTools.DriveTest.Run x
    /// </summary>
    public static class DriveTest
    {
        const float Dt = .02f;
        static readonly System.Reflection.MethodInfo Fixed = typeof(CarController).GetMethod("FixedUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        [MenuItem("Slag Bowl/Test Drift and Flips")]
        static void Menu() { Debug.Log(Run("")); }

        public static string Run(string unused)
        {
            var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup();
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(4000, 1, 4000); Physics.SyncTransforms();
                var T = GameTuning.I; b.AppendLine("tiers at charge " + T.driftTier1 + " / " + T.driftTier2 + " / " + T.driftTier3 + ", boost cap x" + T.boostCap);

                // 1. drift charge reaching each tier, steering into the turn and with the stick neutral
                foreach (float steer in new[] { 1f, .3f })
                {
                    var car = Spawn(); Drive(car, new DriveCommand { throttle = 1 }, 3f); float start = car.ForwardSpeed;
                    var c = new DriveCommand { throttle = 1, drift = true, steer = 1 }; Drive(car, c, Dt); c.steer = steer; // a full flick starts the drift, then hold the stick
                    float t = 0, slip = 0, low = 99; float[] at = { -1, -1, -1 }; int frames = 0;
                    while (t < 5 && at[2] < 0 && car.Drifting) { Drive(car, c, Dt); t += Dt; frames++; slip += Mathf.Abs(Mathf.Atan2(car.LateralSpeed, Mathf.Max(.1f, car.ForwardSpeed)) * Mathf.Rad2Deg); low = Mathf.Min(low, car.ForwardSpeed); int k = car.DriftTier; for (int i = 0; i < k; i++) if (at[i] < 0) at[i] = t; }
                    float before = car.ForwardSpeed; Drive(car, new DriveCommand { throttle = 1 }, Dt); float kick = car.ForwardSpeed - before; float peak = 0; for (int i = 0; i < 40; i++) { Drive(car, new DriveCommand { throttle = 1 }, Dt); peak = Mathf.Max(peak, car.ForwardSpeed); }
                    b.AppendLine(string.Format("drift, stick {0}: yellow {1:0.00}s, orange {2:0.00}s, red {3:0.00}s | avg slide angle {10:0} deg, slowest {11:0.0} m/s | speed {4:0.0} m/s before drift, {5:0.0} at release, +{6:0.0} kick, peak {7:0.0} in 0.8s (top {8:0.0}, cap {9:0.0})",
                        steer >= 1 ? "into turn" : "light", at[0], at[1], at[2], start, before, kick, peak, car.TopSpeed, car.TopSpeed * T.boostCap, slip / Mathf.Max(1, frames), low));
                    Object.DestroyImmediate(car.gameObject);
                }
                {   // frame by frame look at a committed drift
                    var car = Spawn(); Drive(car, new DriveCommand { throttle = 1 }, 3f); var fr = new StringBuilder("drift frames (yaw deg/s, slip deg, drifting):");
                    for (int i = 0; i < 30; i++) { Drive(car, new DriveCommand { throttle = 1, steer = 1, drift = true }, Dt); if (i % 3 == 0) { var hv = Vector3.ProjectOnPlane(car.Body.linearVelocity, Vector3.up); fr.AppendFormat(" [{0:0} {1:0} {2}]", car.Body.angularVelocity.y * Mathf.Rad2Deg, Vector3.SignedAngle(Vector3.ProjectOnPlane(car.transform.forward, Vector3.up), hv, Vector3.up), car.Drifting ? 1 : 0); } }
                    b.AppendLine(fr.ToString()); Object.DestroyImmediate(car.gameObject);
                }
                // turn rate at speed: plain steering, plain handbrake, committed drift
                foreach (var m in new[] { "steer", "drift" })
                {
                    var car = Spawn(); Drive(car, new DriveCommand { throttle = 1 }, 3f); float h0 = car.transform.eulerAngles.y, sp = car.Body.linearVelocity.magnitude;
                    Drive(car, new DriveCommand { throttle = 1, steer = 1, drift = m == "drift" }, 1f); float turned = Mathf.DeltaAngle(h0, car.transform.eulerAngles.y);
                    var hv = Vector3.ProjectOnPlane(car.Body.linearVelocity, Vector3.up); float travel = Vector3.SignedAngle(Vector3.forward * 0 + Quaternion.Euler(0, h0, 0) * Vector3.forward, hv, Vector3.up);
                    b.AppendLine(string.Format("1 s full right at {0:0} m/s, {1}: nose turned {2:0} deg, travel turned {3:0} deg, speed now {4:0.0}", sp, m, turned, travel, hv.magnitude)); Object.DestroyImmediate(car.gameObject);
                }

                // 2. chained mini-turbos: three orange drifts back to back, then one after a long pause
                {
                    var car = Spawn(); Drive(car, new DriveCommand { throttle = 1 }, 3f); var line = new StringBuilder("chain:");
                    for (int n = 0; n < 4; n++)
                    {
                        if (n == 3) Drive(car, new DriveCommand { throttle = 1 }, 1.5f); // wait past the chain window
                        float s = n % 2 == 0 ? 1 : -1; var c = new DriveCommand { throttle = 1, drift = true, steer = s }; float t = 0; while (car.DriftTier < 2 && t < 4) { Drive(car, c, Dt); t += Dt; }
                        Drive(car, new DriveCommand { throttle = 1 }, Dt); line.AppendFormat(" [{0}drift {1}: chain x{2}, boost {3:0.00}s]", n == 3 ? "after pause, " : "", n + 1, car.Chain, car.MiniBoost);
                        Drive(car, new DriveCommand { throttle = 1 }, .3f);
                    }
                    b.AppendLine(line.ToString()); Object.DestroyImmediate(car.gameObject);
                }

                // 2b. turbo: holding the button empties the tank and stays empty, waiting does nothing, each drift tier refills some
                {
                    var car = Spawn(); car.turbo = 100; var go = new DriveCommand { throttle = 1, turbo = true }; float t = 0; while (car.turbo > 0 && t < 20) { Drive(car, go, Dt); t += Dt; }
                    Drive(car, go, Dt); int on = 0; for (int i = 0; i < 250; i++) { Drive(car, go, Dt); if (car.Boosting) on++; } float held = car.ForwardSpeed;
                    Drive(car, new DriveCommand { throttle = 1 }, 10); b.AppendLine(string.Format("turbo: full tank lasts {0:0.0}s, then boosting {1}/250 steps with the button held (speed {2:0.0}, top {3:0.0}), tank after 10 s of waiting {4:0.0}", t, on, held, car.TopSpeed, car.turbo));
                    for (int k = 1; k <= 3; k++)
                    {
                        car.turbo = 0; Drive(car, new DriveCommand { throttle = 1 }, 2); float d = 0; while (car.DriftTier < k && d < 5) { Drive(car, new DriveCommand { throttle = 1, drift = true, steer = 1 }, Dt); d += Dt; }
                        float before = car.turbo; Drive(car, new DriveCommand { throttle = 1 }, Dt); b.AppendLine(string.Format("  drift tier {0} after {1:0.00}s: tank {2:0} -> {3:0}, burst {4:0.00}s", k, d, before, car.turbo, car.MiniBoost));
                    }
                    Object.DestroyImmediate(car.gameObject);
                    var foe = Vehicle.Spawn(T.vehicles[0], Color.blue, new Vector3(50, .6f, 0), Quaternion.identity, "FOE", false, new Mods(), 300, 1).car; foe.turbo = 0; Drive(foe, new DriveCommand(), 2); b.AppendLine(string.Format("  rival tank after 2 s of waiting: {0:0.0}", foe.turbo)); Object.DestroyImmediate(foe.gameObject);
                }

                // 3. double jump: straight, and every flip direction, from a rolling start
                foreach (var dir in new[] { "straight", "front", "back", "left", "right" })
                {
                    var car = Spawn(); Drive(car, new DriveCommand { throttle = .6f }, 1.5f); Drive(car, new DriveCommand(), .3f);
                    Drive(car, new DriveCommand { jump = true }, Dt); float t = 0; while (car.Grounded && t < 1) { Drive(car, new DriveCommand(), Dt); t += Dt; }
                    Drive(car, new DriveCommand(), .18f); float y0 = car.transform.position.y;
                    var a = new DriveCommand { jump = true, throttle = dir == "front" ? 1 : dir == "back" ? -1 : 0, steer = dir == "right" ? 1 : dir == "left" ? -1 : 0 };
                    Drive(car, a, Dt); float minUp = 1, top = y0, air = 0; Vector3 spinSide = Vector3.zero;
                    while (!car.Grounded && air < 4) { Drive(car, new DriveCommand(), Dt); air += Dt; minUp = Mathf.Min(minUp, car.transform.up.y); top = Mathf.Max(top, car.transform.position.y); if (car.Flipping && spinSide == Vector3.zero && Mathf.Abs(car.transform.up.y) < .3f) spinSide = car.transform.up; }
                    Drive(car, new DriveCommand(), .1f); float tilt = Vector3.Angle(car.transform.up, Vector3.up); var fwd = Vector3.ProjectOnPlane(car.transform.forward, Vector3.up).normalized;
                    // which way the roof pointed a quarter turn in (first time it was on its side), relative to the heading: forward = front flip, back = back flip, sideways = roll
                    string side = spinSide == Vector3.zero ? "-" : Vector3.Dot(spinSide, fwd) > .5f ? "roof toward front" : Vector3.Dot(spinSide, fwd) < -.5f ? "roof toward back" : Vector3.Dot(spinSide, Vector3.Cross(Vector3.up, fwd)) > 0 ? "roof toward right" : "roof toward left";
                    b.AppendLine(string.Format("{0,-8}: did '{1}', rose {2:0.0} m after 2nd jump, most inverted up.y {3:0.00} ({4}), airtime {5:0.00}s, landed {6:0.0} deg from upright, trick boost {7:0.00}s",
                        dir, car.LastAirMove, top - y0, minUp, side, air, tilt, car.MiniBoost));
                    Object.DestroyImmediate(car.gameObject);
                }
            }
            catch (System.Exception e) { b.AppendLine("EXC " + e); }
            finally
            {
                Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true);
            }
            string r = b.ToString(); System.IO.Directory.CreateDirectory("DevBridge"); System.IO.File.WriteAllText("DevBridge/drive_test.txt", r); return r;
        }

        static CarController Spawn()
        {
            var T = GameTuning.I; var v = Vehicle.Spawn(T.vehicles[0], Color.red, new Vector3(0, .6f, 0), Quaternion.identity, "TEST", true, new Mods(), 300, 0);
            Physics.SyncTransforms(); Drive(v.car, new DriveCommand(), .8f); return v.car;
        }
        /// <summary>Runs the car's physics step and the physics engine for this many seconds.</summary>
        static void Drive(CarController car, DriveCommand c, float seconds)
        {
            for (float t = 0; t < seconds - 1e-4f; t += Dt) { car.cmd = c; Fixed.Invoke(car, null); Physics.Simulate(Dt); }
        }
    }
}
