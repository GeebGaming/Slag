using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Runs the main menu's background derby by hand for a while (menu phase, no player), checks cars can hurt and wreck
    /// each other there, and renders the menu over it: DevBridge/attract_test.txt and attract_menu.jpg.</summary>
    public static class AttractTest
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        [MenuItem("Crash Crew/Test Menu Derby")] static void Menu() { Run(); }
        public static void Batch() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); Run(); }
        static void Run()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var mode = Physics.simulationMode; var b = new StringBuilder(); var seen = new System.Collections.Generic.Dictionary<string, int>(); bool log = Debug.unityLogger.logEnabled;
            try
            {
                Physics.simulationMode = SimulationMode.Script; var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); g.arena = Arena.Build(0); g.phase = GameManager.Phase.Menu;
                var camGo = new GameObject("Main Camera"); var cam = camGo.AddComponent<Camera>(); cam.farClipPlane = 1700; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var cc = camGo.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam; g.cam = cc;
                var fx = new GameObject("FX").AddComponent<FX>(); typeof(FX).GetMethod("Awake", F).Invoke(fx, null);
                Attract.Begin(); var at = Object.FindFirstObjectByType<Attract>(); b.AppendLine("attract on=" + Attract.On + " live=" + g.Live + " cars=" + g.vehicles.Count);
                void Call(Object o, string m) { if (!o) return; var f = o.GetType().GetMethod(m, F); if (f == null) return; try { f.Invoke(o, null); } catch (TargetInvocationException e) { string k = e.InnerException.GetType().Name + ": " + e.InnerException.Message + " " + e.InnerException.StackTrace.Split('\n')[0]; seen[k] = seen.TryGetValue(k, out int n) ? n + 1 : 1; } }
                Physics.SyncTransforms(); Debug.unityLogger.logEnabled = false; float hp0 = 0; foreach (var v in g.vehicles) hp0 += v.health; Vector3 start = g.vehicles[0].transform.position; float moved = 0;
                for (int s = 0; s < 300; s++)
                {
                    foreach (var v in g.vehicles.ToArray()) { if (!v) continue; Call(v.GetComponent<AIDriver>(), "Update"); Call(v, "Update"); }
                    for (int k = 0; k < 4; k++) { foreach (var v in g.vehicles) if (v && v.car.enabled) Call(v.car, "FixedUpdate"); foreach (var q in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Call(q, "FixedUpdate"); Physics.Simulate(.02f); }
                    foreach (var v in g.vehicles) if (v) Call(v.car, "Update"); Call(at, "Update"); Call(at, "LateUpdate");
                    if (s % 30 == 15) { var v = g.vehicles[Random.Range(0, g.vehicles.Count)]; if (v && v.Alive) { typeof(Vehicle).GetField("shield", F).SetValue(v, 0f); Explode.Damage(v.Center + Random.onUnitSphere * 2, 6, 45, 11, null, null, "Test"); } }
                    foreach (var v in g.vehicles) if (v) typeof(Vehicle).GetField("shield", F).SetValue(v, 0f);
                }
                Debug.unityLogger.logEnabled = log; float hp1 = 0; int dead = 0; foreach (var v in g.vehicles) if (v) { hp1 += v.health; if (!v.Alive) dead++; } if (g.vehicles[0]) moved = Vector3.Distance(start, g.vehicles[0].transform.position);
                b.AppendLine("after 300 steps (24 s): cars " + g.vehicles.Count + ", wrecked " + dead + ", armor " + hp0.ToString("0") + " -> " + hp1.ToString("0") + ", first car moved " + moved.ToString("0") + " m, exceptions " + seen.Count); foreach (var kv in seen) b.AppendLine("x" + kv.Value + " " + kv.Key);
                g.phase = GameManager.Phase.Map; Call(at, "Update"); b.AppendLine("left the menu: attract on=" + Attract.On + " live=" + g.Live + " cars=" + g.vehicles.Count); g.phase = GameManager.Phase.Menu; Attract.Begin(); for (int s = 0; s < 40; s++) { for (int k = 0; k < 4; k++) { foreach (var v in g.vehicles) if (v && v.car.enabled) Call(v.car, "FixedUpdate"); Physics.Simulate(.02f); } Call(at, "LateUpdate"); }
                FX.Explosion(g.vehicles[1].Center, 7.5f, null); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(.35f, false, false, false);
                // the main menu page over it
                Canvas menu = null; try { CrashCrew.Menu.I = null; CrashCrew.Menu.Create(); CrashCrew.Menu.I.Main(); menu = CrashCrew.Menu.I.canvas; } catch (System.Exception e) { b.AppendLine("menu page skipped: " + (e.InnerException ?? e).Message); }
                var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = g.arena.rig.Grade();
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) { if (!cv.isRootCanvas) continue; cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 1; }
                Canvas.ForceUpdateCanvases(); cam.Render(); cam.Render(); var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); RenderTexture.active = null;
                Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/attract_menu.jpg", t.EncodeToJPG(88)); rt.Release(); b.AppendLine("camera at " + cam.transform.position.ToString("0") + " looking " + cam.transform.forward.ToString("0.00"));
            }
            catch (System.Exception e) { b.AppendLine("EXCEPTION " + e); }
            finally { Debug.unityLogger.logEnabled = log; Physics.simulationMode = mode; File.WriteAllText("DevBridge/attract_test.txt", b.ToString()); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = null; ChaseCamera.I = null; CrashCrew.Menu.I = null; }
        }
    }
}
