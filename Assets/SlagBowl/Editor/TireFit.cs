using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Measures how deep each tire cuts into the bodywork while steering and bouncing. No rendering and no Play mode.
    /// Dev bridge: call SlagBowl.EditorTools.TireFit.Run file.txt     and     call SlagBowl.EditorTools.TireFit.Travel file.txt</summary>
    public static class TireFit
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        const float Dt = .02f;
        static readonly string[] Names = { "steel", "dark", "gun", "chrome", "raw", "rust", "black", "rubber", "trim", "glass", "copper", "brass", "head", "tail", "amber", "white", "heal", "nitro", "flame", "yellow", "red", "canvas", "wood", "hot", "cyan", "violet", "void" };
        static string Finish(Vector2 uv) { if (uv.y > .4f && uv.y < .6f) return "paint"; int k = (int)(uv.x * 16) + (uv.y > .5f ? 16 : 0); return k < Names.Length ? Names[k] : "other"; }

        static IEnumerable<(string name, int id, int kit)> Cars() { var T = GameTuning.I; for (int i = 0; i < T.vehicles.Length; i++) yield return (T.vehicles[i].name, i, -1); for (int k = 0; k < 5; k++) yield return ("KIT" + k, 0, k); }

        /// <summary>Everything on the chassis close to a wheel, as points no more than 3 cm apart.</summary>
        static List<(Vector3 p, string what)> Points(VehicleRig rig)
        {
            var all = new List<(Vector3, string)>(); var seen = new HashSet<(int, int, int, string)>();
            foreach (var f in rig.body.GetComponentsInChildren<MeshFilter>())
            {
                var m = f.sharedMesh; if (!m || !m.isReadable) continue; var to = rig.root.worldToLocalMatrix * f.transform.localToWorldMatrix; var v = m.vertices; var uv = m.uv; var t = m.triangles; string tag = f.name == "Body" ? "" : f.name + " ";
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = to.MultiplyPoint3x4(v[t[i]]), b = to.MultiplyPoint3x4(v[t[i + 1]]), c = to.MultiplyPoint3x4(v[t[i + 2]]); bool near = false; var mid = (a + b + c) / 3; float size = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                    foreach (var q in rig.pivots) if ((mid - q).magnitude < 1.3f + size) near = true; if (!near) continue;
                    string what = tag + (uv.Length > 0 ? Finish(uv[t[i]]) : "other"); int n = Mathf.Clamp(Mathf.CeilToInt(size / .03f), 1, 60); for (int x = 0; x <= n; x++) for (int y = 0; y <= n - x; y++) { var p = a + (b - a) * x / n + (c - a) * y / n; if (seen.Add((Mathf.RoundToInt(p.x * 60), Mathf.RoundToInt(p.y * 60), Mathf.RoundToInt(p.z * 60), what))) all.Add((p, what)); }
                }
            }
            return all;
        }

        /// <summary>The deepest cut of one tire, standing at c and turned by steer, into the points around it. body: where the chassis is.</summary>
        static (float d, string what, Vector3 at) Cut(VehicleRig rig, int i, Vector3 c, float steer, Matrix4x4 body, List<(Vector3 p, string what)> pts)
        {
            var w = rig.wheels[i]; var b = w.GetComponent<MeshFilter>().sharedMesh.bounds; float R = b.extents.y * w.localScale.y, half = b.extents.x * w.localScale.x; var back = Quaternion.Inverse(Quaternion.Euler(0, rig.pivots[i].z > .6f ? steer : 0, 0)); (float d, string what, Vector3 at) worst = (0, "", Vector3.zero);
            foreach (var (p, what) in pts) { var q = back * (body.MultiplyPoint3x4(p) - c); float x = Mathf.Abs(q.x); if (x >= half) continue; float r = Mathf.Sqrt(q.y * q.y + q.z * q.z), k = x / half, top = R * (1 - .012f * k * k - .05f * Mathf.Pow(k, 7)); if (r >= top || r < R * .62f) continue; float d = Mathf.Min(top - r, half - x); if (d > worst.d) worst = (d, what, p); }
            return worst;
        }
        /// <summary>Every body, and every body with every car's door plates, as the garage and the rivals can combine them.</summary>
        static IEnumerable<(string name, int id, int kit)> All() { foreach (var c in Cars()) if (c.kit < 0) yield return c; for (int id = 0; id < PackModel.Kit.Length; id++) for (int k = 0; k < 5; k++) yield return ("KIT" + k + " " + GameTuning.I.vehicles[id].name, id, k); }
        static List<(Vector3 p, string what)>[] Near(VehicleRig rig) { rig.body.localPosition = Vector3.zero; rig.body.localRotation = Quaternion.identity; var pts = Points(rig); var mine = new List<(Vector3 p, string what)>[rig.wheels.Count]; for (int i = 0; i < mine.Length; i++) { var c = rig.pivots[i]; float far = rig.radii[i] + .45f; mine[i] = pts.FindAll(q => (q.p - c).sqrMagnitude < far * far); } return mine; }

        /// <summary>Measures how far up each tire can move, straight and at any lock, and prints the table for CarModels.cs.</summary>
        public static string Rooms(string file)
        {
            var o = new StringBuilder(); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Layers.Setup(); foreach (var (name, id, kit) in Cars())
                {
                    var v = Vehicle.Spawn(GameTuning.I.vehicles[id], Color.red, Vector3.zero, Quaternion.identity, "TEST", true, new Mods(), 300, 0, kit); var rig = v.rig; foreach (Transform t in rig.socket) t.gameObject.SetActive(false); var mine = Near(rig); var room = new float[] { .28f, .28f, .28f }; var why = new string[] { "", "", "" };
                    for (int i = 0; i < rig.wheels.Count; i++)
                    {
                        float z = rig.pivots[i].z; int a = z > .6f ? 0 : z > -.9f ? 1 : 2; bool stop = false; for (float up = 0; up <= .285f && !stop; up += .01f) foreach (float st in a == 0 ? new[] { 0f, 14, -14, 28, -28 } : new[] { 0f }) { var c = Cut(rig, i, rig.Hub(i) + Vector3.up * up, st, Matrix4x4.identity, mine[i]); if (c.d <= .012f) continue; stop = true; if (up - .01f < room[a]) { room[a] = up - .01f; why[a] = c.what + " " + c.d.ToString("0.000") + " " + c.at.ToString("0.00") + " lock " + st; } break; }
                    }
                    o.Append(string.Format("{{ \"{0}\", new[] {{ {1:0.00}f, {2:0.00}f, {3:0.00}f }} }},  // front: {4} | middle: {5} | rear: {6}\n", name, room[0], room[1], room[2], why[0], why[1], why[2])); Object.DestroyImmediate(v.gameObject);
                }
            }
            finally { SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            System.IO.File.WriteAllText(file, o.ToString()); return "written";
        }

        /// <summary>Uses the car's own way of placing its wheels and body, so it checks what is really shown.</summary>
        public static string Run(string file)
        {
            var o = new StringBuilder(); var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Layers.Setup(); var show = typeof(CarController).GetMethod("PlaceWheels", Any); var travF = typeof(CarController).GetField("travel", Any); var steerF = typeof(CarController).GetField("steerVis", Any); var liftF = typeof(CarController).GetField("lift", Any);
                foreach (var (name, id, kit) in All())
                {
                    var v = Vehicle.Spawn(GameTuning.I.vehicles[id], Color.red, Vector3.zero, Quaternion.identity, "TEST", true, new Mods(), 300, 0, kit); var rig = v.rig; var car = v.car; foreach (Transform t in rig.socket) t.gameObject.SetActive(false);
                    var mine = Near(rig); var trav = (float[])travF.GetValue(car); float lowest = 9, highest = -9, most = 0; o.Append(name + ":");
                    foreach (var (pose, steer, up, lean) in new[] { ("rest", 0f, 0f, 0f), ("turning", 28f, 0f, 5f), ("bump", 0f, .28f, 0f), ("bump and turning", 28f, .28f, 5f), ("one side up", 28f, .2f, 5f), ("hanging", 28f, -.3f, 0f) })
                    {
                        (float d, string what, Vector3 at) worst = (0, "", Vector3.zero);
                        for (int sg = -1; sg <= (steer > 0 ? 1 : -1); sg += 2) foreach (float part in steer > 0 ? new[] { .5f, 1f } : new[] { 1f }) foreach (float roll in lean > 0 ? new[] { -lean, lean } : new[] { 0f })
                        {
                            for (int i = 0; i < trav.Length; i++) trav[i] = pose == "one side up" && rig.pivots[i].x * sg < 0 ? -.1f : up;
                            steerF.SetValue(car, steer * sg * part); liftF.SetValue(car, 0f); rig.body.localRotation = Quaternion.Euler(lean > 0 ? 2.5f * sg : 0, 0, roll); show.Invoke(car, null); most = Mathf.Max(most, rig.body.localPosition.y); var body = rig.root.worldToLocalMatrix * rig.body.localToWorldMatrix;
                            for (int i = 0; i < trav.Length; i++) { var w = rig.wheels[i]; float foot = w.localPosition.y - w.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y * w.localScale.y - trav[i]; lowest = Mathf.Min(lowest, foot); highest = Mathf.Max(highest, foot); var c = Cut(rig, i, w.localPosition, steer * sg * part, body, mine[i]); if (c.d > worst.d) worst = c; }
                        }
                        o.Append(string.Format("  {0} {1:0.000}{2}", pose, worst.d, worst.d > .015f ? " (" + worst.what + " " + worst.at.ToString("0.00") + ")" : ""));
                    }
                    o.Append(string.Format("  | foot {0:0.000}..{1:0.000}, body up at most {2:0.00}\n", lowest, highest, most)); Object.DestroyImmediate(v.gameObject);
                }
            }
            finally { SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            System.IO.File.WriteAllText(file, o.ToString()); return "written";
        }

        /// <summary>How far the wheels really move: over bumps at speed, and landing from a jump. Also prints the car's path, to prove handling did not change.</summary>
        public static string Travel(string file)
        {
            var o = new StringBuilder(); var home = SceneManager.GetActiveScene(); var mode = Physics.simulationMode; float fdt = Time.fixedDeltaTime; var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                Physics.simulationMode = SimulationMode.Script; Time.fixedDeltaTime = Dt; Layers.Setup(); var rnd = new System.Random(5); Random.InitState(5);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(4000, 1, 4000);
                for (int i = 0; i < 900; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); float h = .06f + .2f * (float)rnd.NextDouble(), w = 2.5f + 4 * (float)rnd.NextDouble(); g.transform.position = new Vector3((float)rnd.NextDouble() * 70 - 35, 0, 15 + (float)rnd.NextDouble() * 250); g.transform.localScale = new Vector3(w, h * 2, w); Object.DestroyImmediate(g.GetComponent<Collider>()); var mc = g.AddComponent<MeshCollider>(); mc.convex = true; }
                Physics.SyncTransforms(); var step = typeof(CarController).GetMethod("FixedUpdate", Any); var travF = typeof(CarController).GetField("travel", Any);
                foreach (var (name, id, kit) in Cars())
                {
                    var v = Vehicle.Spawn(GameTuning.I.vehicles[id], Color.red, new Vector3(0, .6f, 0), Quaternion.identity, "TEST", true, new Mods(), 300, 0, kit); Physics.SyncTransforms(); var car = v.car; var up = new List<float>(); float land = 0, bank = 0;
                    for (int k = 0; k < 500; k++) { car.cmd = new DriveCommand { throttle = 1, steer = Mathf.Sin(k * .05f) * .6f }; step.Invoke(car, null); Physics.Simulate(Dt); if (k > 50 && car.Grounded) foreach (float t in (float[])travF.GetValue(car)) up.Add(t); }
                    var end = car.transform.position; up.Sort(); car.Teleport(new Vector3(0, 5, -60), Quaternion.identity); for (int k = 0; k < 100; k++) { car.cmd = new DriveCommand(); step.Invoke(car, null); Physics.Simulate(Dt); if (k > 5) foreach (float t in (float[])travF.GetValue(car)) land = Mathf.Max(land, t); }
                    float Q(float q) { return up[(int)((up.Count - 1) * q)]; } o.Append(string.Format("{0} | half {1:0.000}  90% {2:0.000}  99% {3:0.000}  most {4:0.000}  landing {5:0.000} | end {6:0.0000} {7:0.0000} {8:0.0000}\n", name, Q(.5f), Q(.9f), Q(.99f), Q(1), land, end.x, end.y, end.z)); Object.DestroyImmediate(v.gameObject);
                }
            }
            finally { Physics.simulationMode = mode; Time.fixedDeltaTime = fdt; SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            System.IO.File.WriteAllText(file, o.ToString()); return "written";
        }
    }
}
