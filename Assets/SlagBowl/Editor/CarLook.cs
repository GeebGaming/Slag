using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Photographs the cars in a plain studio, outside Play mode, a few pictures per call. Dev bridge:
    /// call SlagBowl.EditorTools.CarLook.Shot file,car,kit(-1 for its own body)[,old][,light][,gun][,wreck][,hurt]  writes DevBridge/cars/(file)_f.jpg and _r.jpg</summary>
    public static class CarLook
    {
        /// <summary>Draws a player car and 12 rivals 15 times, old look and new look by turns, and reports the time per picture. Cars only, no arena.</summary>
        public static string Bench(string a)
        {
            var home = SceneManager.GetActiveScene(); var b = new StringBuilder(); bool was = PackModel.Modelled; var ms = new[] { new System.Collections.Generic.List<double>(), new System.Collections.Generic.List<double>() };
            for (int round = 0; round < 4; round++)
            {
                int look = round % 2; var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); PackModel.Modelled = look == 1; var rt = RenderTexture.GetTemporary(1920, 1080, 24); var px = new Texture2D(1, 1);
                try
                {
                    var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 25, 0); var T = GameTuning.I; int tris = 0;
                    for (int i = 0; i < 13; i++) { var g = new GameObject("car").transform; g.position = i == 0 ? Vector3.zero : new Vector3((i % 4 - 1.5f) * 6, 0, 8 + i / 4 * 8); int c = i % 6; var d = T.vehicles[c]; var m = PackModel.Mat(d.hullHex, GameTuning.Paints[GameTuning.StartPaint(c)], false); var rig = PackModel.BuildVehicle(d, g, m, i == 0 ? -1 : PackModel.Kit[c % PackModel.Kit.Length], i > 0); BodyCutOn(rig, m); foreach (var f in g.GetComponentsInChildren<MeshFilter>()) tris += (int)(f.sharedMesh.GetIndexCount(0) / 3); }
                    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.transform.position = new Vector3(0, 4, -8); cam.transform.LookAt(new Vector3(0, 1, 8)); cam.targetTexture = rt;
                    for (int i = 0; i < 18; i++) { var w = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; if (i > 2) ms[look].Add(w.Elapsed.TotalMilliseconds); }
                    if (round < 2) b.Append((look == 1 ? "new " : "old ") + tris / 1000 + "k triangles; "); cam.targetTexture = null;
                }
                catch (System.Exception e) { b.Append(" EXC " + e.Message); }
                finally { PackModel.Modelled = was; Object.DestroyImmediate(px); RenderTexture.ReleaseTemporary(rt); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            }
            for (int i = 0; i < 2; i++) { ms[i].Sort(); b.Append((i == 1 ? "new " : "old ") + ms[i][ms[i].Count / 2].ToString("0.00") + " ms (middle of " + ms[i].Count + "), "); } return b.ToString();
        }
        /// <summary>How long each car takes to appear for the first time (reading the file, then cutting the panels). 1 = new, 0 = old.</summary>
        public static string First(string a)
        {
            bool was = PackModel.Modelled; PackModel.Modelled = a != "0"; PackModel.ForgetCars(); var b = new StringBuilder(); var T = GameTuning.I;
            for (int i = 0; i < 22; i++) { int c = i % 11, k = i < 11 ? -1 : PackModel.Kit[c % PackModel.Kit.Length]; if (i > 16) break; var g = new GameObject("car"); var d = T.vehicles[c]; var m = PackModel.Mat(d.hullHex, Color.red); var w = System.Diagnostics.Stopwatch.StartNew(); var rig = PackModel.BuildVehicle(d, g.transform, m, k, i > 10); var t = w.ElapsedMilliseconds; BodyCutOn(rig, m); b.Append(d.name + (k < 0 ? "" : " rival") + " " + t + "+" + (w.ElapsedMilliseconds - t) + "  "); Object.DestroyImmediate(g); }
            PackModel.Modelled = was; return b.ToString();
        }
        static void BodyCutOn(VehicleRig rig, Material m) { Vehicle.CutBody(rig, m, (i, t, u) => { }); }
        /// <summary>1 = new car models, 0 = the old block cars, until scripts reload.</summary>
        public static string Use(string a) { PackModel.Modelled = a != "0"; return "modelled " + PackModel.Modelled; }
        public static string Reload(string a) { PackModel.ForgetCars(); return "cars reloaded"; }
        /// <summary>Holds the car the way the suspension would: poseSTEER_UP_LEAN, in degrees, metres and degrees. A fourth value shows the tires as they were before they were slimmed.</summary>
        static void Pose(VehicleRig rig, string[] q)
        {
            float steer = float.Parse(q[0]), up = float.Parse(q[1]), lean = float.Parse(q[2]), need = 0; rig.body.localRotation = Quaternion.Euler(0, 0, lean); bool was = q.Length > 3;
            for (int i = 0; i < rig.wheels.Count; i++) { var p = was ? rig.pivots[i] : rig.Hub(i); need = Mathf.Max(need, up + p.y - (rig.body.localRotation * p).y - rig.room[i]); p.y += up; rig.wheels[i].localPosition = p; rig.wheels[i].localRotation = Quaternion.Euler(0, p.z > .6f ? steer : 0, 0); if (was) rig.wheels[i].localScale = Vector3.Scale(rig.wheels[i].localScale, new Vector3(1 / VehicleRig.Narrow, 1 / VehicleRig.Slim, 1 / VehicleRig.Slim)); }
            rig.body.localPosition = Vector3.up * (was ? 0 : need); rig.root.localPosition = Vector3.down * up;
        }
        public static string Shot(string a)
        {
            var s = a.Split(','); int car = int.Parse(s[1]), kit = int.Parse(s[2]); bool Has(string k) { return System.Array.IndexOf(s, k) > 2; } var b = new StringBuilder(); Directory.CreateDirectory("DevBridge/cars");
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool was = PackModel.Modelled;
            try
            {
                PackModel.Modelled = !Has("old"); Assets.SurfaceGlobals(false, 1, new Color(.42f, .36f, .28f), Color.black); var T = GameTuning.I; var d = T.vehicles[car]; var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(60, 1, 60); ground.GetComponent<Renderer>().sharedMaterial = Assets.Surface("", new Color(.45f, .44f, .42f), .1f, 0);
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.8f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 25, 0);
                var paint = GameTuning.Paints[GameTuning.StartPaint(car)]; Transform g; VehicleRig rig; var clock = System.Diagnostics.Stopwatch.StartNew();
                if (Has("hurt")) { var v = Vehicle.Spawn(d, paint, Vector3.zero, Quaternion.identity, "TEST", true, new Mods(), 200, 0, kit); v.Rough(2, 1 << 0 | 1 << 5, 1 << 4 | 1 << 3, 3); g = v.transform; rig = v.rig; }
                else { g = new GameObject("car").transform; var m = PackModel.Mat(d.hullHex, paint, Has("wreck")); rig = PackModel.BuildVehicle(d, g, m, kit, Has("light")); if (Has("gun")) PackModel.BuildWeapon(d.weapon, rig.socket, m); }
                b.Append(d.name + " built in " + clock.ElapsedMilliseconds + " ms, bounds " + rig.bounds + ";"); for (int i = 0; i < rig.wheels.Count; i++) rig.wheels[i].localPosition = rig.Hub(i); foreach (var q in s) if (q.StartsWith("pose")) Pose(rig, q.Substring(4).Split('_')); int tris = 0; foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { int n = (int)(f.sharedMesh.GetIndexCount(0) / 3); tris += n; if (f.name == "Body" || f.name == "Wheel_0") b.Append(" " + f.name + " " + n); } b.Append(" all " + tris);
                float z = Has("close") ? .55f : rig.bounds.size.y > 2 ? 1.1f : .8f; for (int k = 0; k < 2; k++)
                {
                    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 34; cam.nearClipPlane = .05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.55f, .6f, .66f); cam.transform.position = (k == 0 ? new Vector3(-5.2f, 2.5f, 6.4f) : new Vector3(-5, 3, -6.3f)) * z; sun.transform.rotation = Quaternion.Euler(42, k == 0 ? 160 : 25, 0); cam.transform.LookAt(new Vector3(0, .75f * z, 0));
                    var rt = RenderTexture.GetTemporary(1440, 810, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; cam.Render(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1440, 810, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1440, 810), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                    File.WriteAllBytes("DevBridge/cars/" + s[0] + (k == 0 ? "_f.jpg" : "_r.jpg"), t.EncodeToJPG(92)); Object.DestroyImmediate(t); Object.DestroyImmediate(cam.gameObject);
                }
            }
            catch (System.Exception e) { b.Append(" EXC " + e); }
            finally { PackModel.Modelled = was; SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            return b.ToString();
        }
    }
}
