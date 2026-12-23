using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>An arena with its screens up: one shot of a screen showing the crowd feed, one showing the player cam, plus the raw
    /// crowd feed. DevBridge/jumbotron_crowd.jpg, jumbotron_player.jpg, jumbotron_feed.jpg.</summary>
    public static class JumbotronPreview
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        [MenuItem("Crash Crew/Preview Arena Screens")] static void Menu() { Run(); }
        public static void Batch() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); Run(); }
        static void Save(RenderTexture rt, string file) { var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes("DevBridge/" + file, t.EncodeToJPG(88)); }
        static void Run()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); string log = "";
            try
            {
                var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; Layers.Setup(); var T = GameTuning.I; g.arena = Arena.Generate(0, 4242); g.phase = GameManager.Phase.Fight;
                var o = g.arena.nav.Nearest(Vector3.zero); g.player = Vehicle.Spawn(T.vehicles[2], GameTuning.Paints[2], o + Vector3.up * .5f, Quaternion.identity, "YOU", true, new Mods(), 200, 0, PackModel.Kit[2]); g.vehicles.Add(g.player);
                var j = new GameObject("Jumbotron feed").AddComponent<Jumbotron>(); typeof(Jumbotron).GetField("I", F).SetValue(null, j); typeof(Jumbotron).GetMethod("Setup", F).Invoke(j, null); Jumbotron.Build(g.arena);
                var screens = (System.Collections.Generic.List<Transform>)typeof(Jumbotron).GetField("screens", F).GetValue(j); log += "screens " + screens.Count + "\n";
                var feedCam = (Camera)typeof(Jumbotron).GetField("cam", F).GetValue(j); var feed = feedCam.targetTexture; var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = g.arena.rig.Grade();
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 55; cam.farClipPlane = 1700; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
                var s0 = screens[0]; var view = s0.position + s0.forward * -1 * -1 * 0; var toward = -s0.forward; // the quad is turned around, so its back faces the arena
                cam.transform.position = s0.position + s0.parent.forward * 26 + Vector3.up * -3 + s0.parent.right * 6; cam.transform.LookAt(s0.position);
                foreach (var m in new[] { "Crowd", "Player" })
                {
                    typeof(Jumbotron).GetField("mode", F).SetValue(j, System.Enum.Parse(typeof(Jumbotron).GetNestedType("Mode", F), m)); typeof(Jumbotron).GetField("modeT", F).SetValue(j, 5f); typeof(Jumbotron).GetField("tick", F).SetValue(j, 0f); typeof(Jumbotron).GetField("wild", F).SetValue(j, m == "Crowd" ? 1f : 0f);
                    typeof(Jumbotron).GetMethod("LateUpdate", F).Invoke(j, null); feedCam.Render(); var st = (Transform)typeof(Jumbotron).GetField("stands", F).GetValue(j); log += m + ": stands active " + st.gameObject.activeInHierarchy + " at " + st.position + " renderers " + st.GetComponentsInChildren<Renderer>().Length + " cam " + feedCam.transform.position + " fwd " + feedCam.transform.forward + " mask " + feedCam.cullingMask + " far " + feedCam.farClipPlane + " enabled " + feedCam.enabled + "\n"; if (m == "Crowd") Save(feed, "jumbotron_feed.jpg");
                    cam.Render(); cam.Render(); Save(rt, "jumbotron_" + m.ToLower() + ".jpg"); typeof(Jumbotron).GetField("frame", F).SetValue(j, 0); feedCam.enabled = false;
                }
                log += "feed " + feed.width + "x" + feed.height + "\n";
            }
            catch (System.Exception e) { log += "EXCEPTION " + e; }
            finally { File.WriteAllText("DevBridge/jumbotron_test.txt", log); foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); GameManager.I = null; }
        }
    }
}
