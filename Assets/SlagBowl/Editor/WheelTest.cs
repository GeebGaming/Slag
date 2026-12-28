using System.Reflection;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Checks that the visible wheels, the engine revs and the car's speed move together. Steps a car by hand in a throwaway scene, no Play mode.
    /// Dev bridge: call SlagBowl.EditorTools.WheelTest.Run x</summary>
    public static class WheelTest
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        const float Dt = .02f;
        public static string Run(string unused)
        {
            var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup();
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(4000, 1, 4000); Physics.SyncTransforms();
                var T = GameTuning.I; var step = typeof(CarController).GetMethod("FixedUpdate", Any); var turn = typeof(CarController).GetMethod("TurnWheels", Any); var spinF = typeof(CarController).GetField("spin", Any); var engF = typeof(Vehicle).GetField("engine", Any);
                foreach (int id in new[] { 0, 5 })
                {
                    var v = Vehicle.Spawn(T.vehicles[id], Color.red, new Vector3(0, .6f, 0), Quaternion.identity, "TEST", true, new Mods(), 300, 0); Physics.SyncTransforms(); var car = v.car; var eng = (EngineSound)engF.GetValue(v); int back = 0, shifts = 0;
                    void Go(string name, DriveCommand c, float secs)
                    {
                        b.Append("\n" + T.vehicles[id].name + " " + name + " (mph / shown wheel rpm / true rpm / gear / revs):");
                        int every = Mathf.Max(1, Mathf.RoundToInt(secs / Dt / 8)), n = 0;
                        for (float t = 0; t < secs - 1e-4f; t += Dt)
                        {
                            car.cmd = c; step.Invoke(car, null); Physics.Simulate(Dt); var sp = (float[])spinF.GetValue(car); float a0 = sp[0]; int g0 = eng.Gear; float r0 = eng.Rev, w0 = car.WheelSpeed;
                            turn.Invoke(car, new object[] { Dt }); eng.Tick(Mathf.Abs(car.WheelSpeed) / car.TopSpeed, Mathf.Abs(c.throttle), car.Boosting, Dt);
                            if (eng.Gear != g0) shifts++; if (eng.Gear == g0 && car.WheelSpeed > w0 + .05f && eng.Rev < r0 - .02f) back++;
                            if (++n % every == 0) b.Append(string.Format("  {0:0}/{1:0}/{2:0}/{3}/{4:0.00}", car.ForwardSpeed * 2.237f, Mathf.DeltaAngle(a0, sp[0]) / 360 / Dt * 60, car.ForwardSpeed / v.rig.radii[0] * 9.549f, eng.Gear, eng.Rev));
                        }
                    }
                    Go("settle", new DriveCommand(), .8f); Go("full throttle", new DriveCommand { throttle = 1 }, 4); Go("turbo", new DriveCommand { throttle = 1, turbo = true }, 2.4f); Go("drift", new DriveCommand { throttle = 1, steer = 1, drift = true }, 1.2f); Go("coast", new DriveCommand(), 2.4f); Go("brake", new DriveCommand { throttle = -1 }, 2.4f);
                    b.Append("\n  gear changes " + shifts + ", steps where revs fell while the wheels sped up in one gear: " + back + ", wheels at rest " + car.WheelSpeed.ToString("0.0")); Object.DestroyImmediate(v.gameObject);
                }
            }
            finally { Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            Debug.Log("WHEELTEST" + b); return b.ToString();
        }
        /// <summary>For every car and body: the size of the tire you see against the size the spin uses, how far its foot is from the road, and road covered per full turn at several speeds.</summary>
        public static string Roll(string unused)
        {
            var b = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime;
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup();
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(4000, 1, 4000); Physics.SyncTransforms();
                var T = GameTuning.I; var step = typeof(CarController).GetMethod("FixedUpdate", Any); var turn = typeof(CarController).GetMethod("TurnWheels", Any); var spinF = typeof(CarController).GetField("spin", Any); var travF = typeof(CarController).GetField("travel", Any);
                for (int id = 0; id < T.vehicles.Length; id++) for (int body = 0; body < (id < PackModel.Kit.Length ? 2 : 1); body++)
                {
                    var v = Vehicle.Spawn(T.vehicles[id], Color.red, new Vector3(0, .6f, 0), Quaternion.identity, "TEST", true, new Mods(), 300, 0, body == 1 ? PackModel.Kit[id] : -1); Physics.SyncTransforms(); var car = v.car; var rig = v.rig;
                    void Hold(float speed) { car.cmd = new DriveCommand { throttle = speed <= 0 ? 0 : Mathf.Clamp((speed - car.ForwardSpeed) * .5f, -.2f, 1) }; step.Invoke(car, null); Physics.Simulate(Dt); turn.Invoke(car, new object[] { Dt }); }
                    for (int k = 0; k < 60; k++) Hold(0);
                    b.Append("\n" + T.vehicles[id].name + (body == 1 ? " (second body)" : "") + ":");
                    for (int w = 0; w < rig.wheels.Count; w += Mathf.Max(1, rig.wheels.Count - 1))
                    {
                        var m = rig.wheels[w].GetComponent<MeshFilter>().sharedMesh; var sc3 = rig.wheels[w].localScale; float far = 0; Vector2 lo = Vector2.one * 9, hi = -lo; var bins = new float[360]; foreach (var q0 in m.vertices) { var q = Vector3.Scale(q0, sc3); var d = new Vector2(q.z, q.y); far = Mathf.Max(far, d.magnitude); lo = Vector2.Min(lo, d); hi = Vector2.Max(hi, d); int a = (int)Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 360) % 360; bins[a] = Mathf.Max(bins[a], d.magnitude); }
                        int lugs = 0; bool up = bins[359] > far * .97f; for (int a = 0; a < 360; a++) { bool u = bins[a] > far * .97f; if (u && !up) lugs++; if (bins[a] > 0) up = u; }
                        float foot = car.transform.TransformPoint(rig.Hub(w) + Vector3.up * ((float[])travF.GetValue(car))[w]).y - far;
                        b.Append(string.Format("  wheel {0}: spin uses {1:0.000}, seen {2:0.000} (off centre {3:0.000}, {4:0.000}), lugs {5}, foot {6:0.000} above road;", w, rig.Seen(w), far, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lugs, foot));
                    }
                    foreach (var (name, thr, n) in new[] { ("pulling away", 1f, 50), ("braking", -1f, 25) })
                    {   // the first second from a standstill, then hard braking: tread laid down against road covered
                        float z0 = car.transform.position.z, laid = 0; for (int k = 0; k < n; k++) { float a0 = ((float[])spinF.GetValue(car))[0]; car.cmd = new DriveCommand { throttle = thr }; step.Invoke(car, null); Physics.Simulate(Dt); turn.Invoke(car, new object[] { Dt }); laid += Mathf.DeltaAngle(a0, ((float[])spinF.GetValue(car))[0]) * Mathf.Deg2Rad * rig.Seen(0); }
                        b.Append(string.Format("\n   {0}: road {1:0.00} m, tread {2:0.00} m", name, car.transform.position.z - z0, laid));
                    }
                    float R = rig.Seen(0); b.Append("\n   road per turn / tread length, by speed:");
                    foreach (float s in new[] { 1f, 3, 5, 10, 20, 34 })
                    {
                        for (int k = 0; k < 150; k++) Hold(s); float z = car.transform.position.z, turned = 0, sp = car.ForwardSpeed; for (int k = 0; k < 50; k++) { float a0 = ((float[])spinF.GetValue(car))[0]; Hold(s); turned += Mathf.DeltaAngle(a0, ((float[])spinF.GetValue(car))[0]); }
                        float road = car.transform.position.z - z; var shown = rig.wheels[0].GetComponent<MeshFilter>().sharedMesh; b.Append(string.Format("  {0:0.0} m/s {1:0.00} step {2}", sp, road / Mathf.Max(.001f, turned / 360) / (2 * Mathf.PI * R), shown.name.Substring(shown.name.Length - 3)));
                    }
                    Object.DestroyImmediate(v.gameObject);
                }
            }
            finally { Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            return b.ToString();
        }
        /// <summary>Photographs four cars, then close-ups of one tire at each step from full tread to ribs: file.jpg</summary>
        public static string Look(string file)
        {
            string info = ""; var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                var T = GameTuning.I; Stage(); int[] ids = { 0, 1, 5, 6 }; var cars = new System.Collections.Generic.List<GameObject>();
                for (int k = 0; k < 4; k++) { var rig = Car(ids[k], new Vector3(k * 4.6f - 6.9f, 0, 0), k % 2 == 0 ? 215 : 325); cars.Add(rig.root.parent.gameObject); info += T.vehicles[ids[k]].name + " wheel " + rig.wheels[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 + " tris; "; }
                Shoot(file, new Vector3(0, 2.6f, -11.5f), new Vector3(0, .7f, 0), 38); foreach (var g in cars) Object.DestroyImmediate(g);
                for (int k = 0; k < Soft.TreadSteps; k++) for (int v = 0; v < 2; v++)
                {
                    var rig = Car(0, Vector3.zero, 0); var w = rig.wheels[0]; w.SetParent(null, false); w.position = new Vector3(k * .98f - 1.96f, v * 1.1f + .45f, 0); w.rotation = Quaternion.Euler(0, v == 0 ? 55 : 160, 0);
                    w.GetComponent<MeshFilter>().sharedMesh = Soft.Treads(w.GetComponent<MeshFilter>().sharedMesh)[k]; Object.DestroyImmediate(rig.root.parent.gameObject);
                }
                Shoot("close_" + file, new Vector3(0, 1.5f, -5), new Vector3(0, 1, 0), 30);
            }
            finally { SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            return info;
        }
        static void Stage()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(60, 1, 60); ground.GetComponent<Renderer>().sharedMaterial = Assets.Surface("", new Color(.45f, .44f, .42f), .1f, 0);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.8f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 25, 0);
        }
        static VehicleRig Car(int id, Vector3 at, float yaw) { var g = new GameObject("car").transform; g.position = at; g.rotation = Quaternion.Euler(0, yaw, 0); var d = GameTuning.I.vehicles[id]; var rig = PackModel.BuildVehicle(d, g, PackModel.Mat(d.hullHex, GameTuning.Hex(d.hullHex))); for (int i = 0; i < rig.wheels.Count; i++) rig.wheels[i].localPosition = rig.pivots[i]; return rig; }
        static Camera Cam(Vector3 eye, Vector3 to, float fov) { var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = fov; cam.nearClipPlane = .05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.55f, .6f, .66f); cam.transform.position = eye; cam.transform.LookAt(to); return cam; }
        static Texture2D Grab(Camera cam, int w, int h) { var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); return t; }
        static void Shoot(string file, Vector3 eye, Vector3 to, float fov) { var cam = Cam(eye, to, fov); Object.DestroyImmediate(Grab(cam, 1600, 900)); var t = Grab(cam, 1600, 900); System.IO.File.WriteAllBytes("DevBridge/" + file, t.EncodeToJPG(92)); Object.DestroyImmediate(t); Object.DestroyImmediate(cam.gameObject); }

        /// <summary>Writes the old pack tire and every step of the new one to DevBridge/tires/*.txt (points and triangles), to be studied outside the editor. Rendering hundreds of frames in here crashed the graphics driver once.</summary>
        public static string Export(string unused)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool on = Soft.On; int n = 0;
            try
            {
                var C = System.Globalization.CultureInfo.InvariantCulture; System.IO.Directory.CreateDirectory("DevBridge/tires"); void Save(string name, Mesh m) { var b = new StringBuilder(); var v = m.vertices; var q = m.normals; var u = m.uv; for (int i = 0; i < v.Length; i++) b.Append(string.Format(C, "v {0:0.00000} {1:0.00000} {2:0.00000} {3:0.000} {4:0.000} {5:0.000} {6:0.000}\n", v[i].x, v[i].y, v[i].z, q[i].x, q[i].y, q[i].z, u[i].x)); var t = m.triangles; for (int i = 0; i < t.Length; i += 3) b.Append("f " + t[i] + " " + t[i + 1] + " " + t[i + 2] + "\n"); System.IO.File.WriteAllText("DevBridge/tires/" + name + ".txt", b.ToString()); n++; }
                Soft.On = false; Save("old", Car(0, Vector3.zero, 0).wheels[0].GetComponent<MeshFilter>().sharedMesh); Soft.On = true; var all = Soft.Treads(Car(0, Vector3.zero, 0).wheels[0].GetComponent<MeshFilter>().sharedMesh); for (int i = 0; i < all.Length; i++) Save("step" + i, all[i]);
            }
            finally { Soft.On = on; SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            return n + " meshes";
        }
    }
}
