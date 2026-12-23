using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>
    /// Drives every car in the garage on flat ground by stepping the physics by hand (no Play mode), and checks the new cars' perks.
    /// Menu: Crash Crew/Test All Cars, or the dev bridge: call CrashCrew.EditorTools.CarTest.Run x (writes DevBridge/car_test.txt).
    /// </summary>
    public static class CarTest
    {
        const float Dt = .02f;
        static readonly System.Reflection.MethodInfo Fixed = typeof(CarController).GetMethod("FixedUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.FieldInfo Shield = typeof(Vehicle).GetField("shield", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        [MenuItem("Crash Crew/Test All Cars")] static void Menu() { Debug.Log(Run("")); }

        public static string Run(string unused)
        {
            var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup();
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.layer = 0; ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(6000, 1, 6000); Physics.SyncTransforms();
                var T = GameTuning.I;
                b.AppendLine("car        | top m/s (rated) | 0-25 m/s | turn radius @20 | drift to red | best chain | front flip: rose, landed, trick boost | double jump rise | turbo refill | wheels | size LxWxH");
                for (int c = 0; c < T.vehicles.Length; c++)
                {
                    var d = T.vehicles[c]; var car = Spawn(c, Vector3.zero, 0);
                    float t = 0, t25 = -1; while (t < 12) { Drive(car, new DriveCommand { throttle = 1 }, Dt); t += Dt; if (t25 < 0 && car.ForwardSpeed >= 25) t25 = t; }
                    float top = car.ForwardSpeed; Object.DestroyImmediate(car.gameObject);

                    // turn radius: settle at 20 m/s, then full steer for 2 s; radius = speed / yaw rate
                    car = Spawn(c, Vector3.zero, 0); float v = 0; for (int i = 0; i < 600 && car.ForwardSpeed < 20; i++) Drive(car, new DriveCommand { throttle = 1 }, Dt);
                    float rad = 0; int n = 0; for (int i = 0; i < 100; i++) { Drive(car, new DriveCommand { throttle = car.ForwardSpeed < 20 ? .6f : 0, steer = 1 }, Dt); if (i > 40) { float w = Mathf.Abs(car.Body.angularVelocity.y); v = Vector3.ProjectOnPlane(car.Body.linearVelocity, Vector3.up).magnitude; if (w > .01f) { rad += v / w; n++; } } }
                    rad /= Mathf.Max(1, n); Object.DestroyImmediate(car.gameObject);

                    // drift charge to red, and the longest chain of back-to-back orange drifts
                    car = Spawn(c, Vector3.zero, 0); Drive(car, new DriveCommand { throttle = 1 }, 3); var dc = new DriveCommand { throttle = 1, drift = true, steer = 1 }; t = 0; while (car.DriftTier < 3 && t < 5) { Drive(car, dc, Dt); t += Dt; }
                    float red = car.DriftTier >= 3 ? t : -1; Drive(car, new DriveCommand { throttle = 1 }, .4f); int chain = 0;
                    for (int k = 0; k < 6; k++) { float s = k % 2 == 0 ? -1 : 1; float tt = 0; while (car.DriftTier < 2 && tt < 4) { Drive(car, new DriveCommand { throttle = 1, drift = true, steer = s }, Dt); tt += Dt; } Drive(car, new DriveCommand { throttle = 1 }, Dt); chain = Mathf.Max(chain, car.Chain); Drive(car, new DriveCommand { throttle = 1 }, .25f); }
                    Object.DestroyImmediate(car.gameObject);

                    // front flip off a jump, and a straight double jump
                    string Air(bool flip, out float rose)
                    {
                        var a = Spawn(c, Vector3.zero, 0); Drive(a, new DriveCommand { throttle = .6f }, 1.5f); Drive(a, new DriveCommand(), .3f); Drive(a, new DriveCommand { jump = true }, Dt);
                        float tt = 0; while (a.Grounded && tt < 1) { Drive(a, new DriveCommand(), Dt); tt += Dt; } Drive(a, new DriveCommand(), .18f); float y0 = a.transform.position.y, hi = y0;
                        Drive(a, new DriveCommand { jump = true, throttle = flip ? 1 : 0 }, Dt); float air = 0; while (!a.Grounded && air < 4) { Drive(a, new DriveCommand(), Dt); air += Dt; hi = Mathf.Max(hi, a.transform.position.y); }
                        Drive(a, new DriveCommand(), .1f); rose = hi - y0; string r = string.Format("{0:0.0} m, {1:0} deg, {2:0.00}s", rose, Vector3.Angle(a.transform.up, Vector3.up), a.MiniBoost); Object.DestroyImmediate(a.gameObject); return r;
                    }
                    string flipRes = Air(true, out _); Air(false, out float dj);

                    car = Spawn(c, Vector3.zero, 0); car.turbo = 0; t = 0; while (car.turbo < 99.9f && t < 60) { Drive(car, new DriveCommand(), .1f); t += .1f; } float refill = t; var rig = car.GetComponent<Vehicle>().rig; var bb = rig.bounds;
                    int wheels = rig.wheels.Count; Object.DestroyImmediate(car.gameObject);
                    b.AppendLine(string.Format("{0,-10} | {1,5:0.0} ({2:0})      | {3,5:0.00} s  | {4,5:0.0} m         | {5}  | x{6}         | {7}            | {8:0.0} m           | {9:0.0} s       | {10}      | {11:0.0}x{12:0.0}x{13:0.0}",
                        d.name, top, d.topSpeed, t25, rad, red < 0 ? "never  " : red.ToString("0.00") + " s", chain, flipRes, dj, refill, wheels, bb.size.z, bb.size.x, bb.size.y));
                }

                // Dozer perks. Unity only sends collision events in Play mode, so the blade is called directly at the moment of a hit,
                // the same way a real collision calls it, and the ram numbers are worked out from the same formula the game uses
                b.AppendLine();
                var plow = typeof(Vehicle).GetMethod("Plow", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                foreach (int pusher in new[] { 2, 8 })
                {
                    var car = Spawn(pusher, Vector3.zero, 0); for (int i = 0; i < 400 && car.ForwardSpeed < 15; i++) Drive(car, new DriveCommand { throttle = 1 }, Dt);
                    var veh = car.GetComponent<Vehicle>(); var crate = Prop.Make(PropKind.Box, car.transform.position + car.transform.forward * (veh.rig.bounds.max.z + 1.2f) + Vector3.up * .2f, 0, null); Physics.SyncTransforms();
                    if (T.vehicles[pusher].perk == "plow") plow.Invoke(veh, new object[] { crate.body, crate.transform.position });
                    float hi = 0, y0 = crate.transform.position.y; for (int i = 0; i < 60; i++) { Drive(car, new DriveCommand { throttle = 1 }, Dt); hi = Mathf.Max(hi, crate.transform.position.y - y0); }
                    b.AppendLine(string.Format("{0} hits a crate at 15 m/s: crate thrown {1:0.0} m up{2}", T.vehicles[pusher].name, hi, T.vehicles[pusher].perk == "plow" ? " (blade)" : " (no blade: only what physics does in the editor)"));
                    Object.DestroyImmediate(crate.gameObject); Object.DestroyImmediate(car.gameObject);
                }
                // Furnace perk: top speed while boosting, against the Viper
                foreach (int c in new[] { 0, 9 })
                {
                    var car = Spawn(c, Vector3.zero, 0); car.turbo = 100; float best = 0; for (int i = 0; i < 400; i++) { Drive(car, new DriveCommand { throttle = 1, turbo = car.turbo > 5 }, Dt); best = Mathf.Max(best, car.ForwardSpeed); }
                    b.AppendLine(string.Format("{0} on full turbo: peak {1:0.0} m/s", T.vehicles[c].name, best)); Object.DestroyImmediate(car.gameObject);
                }
            }
            catch (System.Exception e) { b.AppendLine("EXC " + e); }
            finally { Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            string r = b.ToString(); System.IO.Directory.CreateDirectory("DevBridge"); System.IO.File.WriteAllText("DevBridge/car_test.txt", r); return r;
        }

        static void Clear(Vehicle v) { if (Shield != null) Shield.SetValue(v, 0f); }
        static CarController Spawn(int c, Vector3 at, float yaw)
        {
            var T = GameTuning.I; var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[c % GameTuning.Paints.Length], at + new Vector3(0, .6f, 0), Quaternion.Euler(0, yaw, 0), "TEST", true, new Mods(), T.vehicles[c].armor, 0);
            Physics.SyncTransforms(); Drive(v.car, new DriveCommand(), .8f); return v.car;
        }
        static void Drive(CarController car, DriveCommand c, float seconds) { for (float t = 0; t < seconds - 1e-4f; t += Dt) { car.cmd = c; Fixed.Invoke(car, null); Physics.Simulate(Dt); } }
    }
}
