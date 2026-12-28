using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    /// <summary>Checks the arena atmosphere without Play mode. Shot map,seed: the same three views without and with it (DevBridge/atmos_(map)_(seed).jpg). Bench map,seed: what it costs per frame. Soak map,seed: a minute of weather, cheers and a wreck.</summary>
    public static class AtmosphereTest
    {
        static string In(System.Func<string> f)
        {
            if (Application.isPlaying) return "not in Play mode"; var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog; float keep = GameTuning.I.atmosphere; var gm = GameManager.I; var cc = ChaseCamera.I;
            try { Layers.Setup(); return f(); }
            catch (System.Exception e) { return "EXC " + e; }
            finally { GameManager.I = gm; ChaseCamera.I = cc; GameTuning.I.atmosphere = keep; RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }
        static Camera Eye(Arena ar)
        {
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1700; cam.fieldOfView = 64; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; ChaseCamera.I = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I.cam = cam; var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = ar.rig.Grade(); return cam;
        }
        static Arena Make(string[] s) { int id = int.Parse(s[0]), seed = int.Parse(s[1]); var a = id == 3 || seed == 0 ? Arena.Build(id) : Arena.Generate(id, seed); Physics.SyncTransforms(); return a; }
        static void Look(Camera c, Arena ar, int view)
        {
            var from = ar.playerStart != Vector3.zero ? ar.playerStart : new Vector3(0, 0, -ar.half * .6f); var to = new Vector3(-from.x, 0, -from.z).normalized; Vector3 eye = from - to * 7 + Vector3.up * 4.4f, look = from + to * 12 + Vector3.up * 2.4f;
            if (view == 1) { if (ar.track.Count > 0) { int i = ar.track.Count / 5; eye = ar.track[i] + Vector3.up * 4; look = ar.track[(i + 7) % ar.track.Count] + Vector3.up * 2.5f; } else { eye = new Vector3(ar.half * .3f, 5, 0); look = eye + new Vector3(10, 1, 14); } } // along the drift track
            if (view == 2) { eye = new Vector3(ar.half * .32f, 5, ar.half * .5f); look = new Vector3(0, 27, ar.half + 14); } // up at the stands
            c.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
        }
        public static string Shot(string a) { var s = a.Split(','); return In(() =>
        {
            const int W = 960, H = 540; var ar = Make(s); var cam = Eye(ar); var sheet = new Texture2D(W * 2, H * 3, TextureFormat.RGB24, false); string info = ar.rig.name + ", wind ";
            for (int view = 0; view < 3; view++) for (int with = 0; with < 2; with++)
            {
                Look(cam, ar, view); FX fx = null; Atmosphere at = null; if (with == 1) { fx = new GameObject("FX").AddComponent<FX>(); typeof(FX).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(fx, null); FX.Rig = ar.rig; at = ar.gameObject.AddComponent<Atmosphere>(); at.Build(); Calm(); for (int i = 0; i < 40; i++) { if (i == 5 && view == 2) Crowd.Cheer(1); at.Step(.03f); foreach (var p in fx.GetComponentsInChildren<ParticleSystem>()) p.Simulate(.03f, false, false, false); } if (view == 0) info += at.Wind.magnitude; }
                var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), with * W, (2 - view) * H); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                if (with == 1) { Strip(ar); Object.DestroyImmediate(fx.gameObject); FX.Rig = null; }
            }
            sheet.Apply(); File.WriteAllBytes("DevBridge/atmos_" + s[0] + "_" + s[1] + ".jpg", sheet.EncodeToJPG(90)); Object.DestroyImmediate(sheet); return info + ", flags " + ar.flagpoles.Count + ", columns " + ar.plumes.Count;
        }); }
        static void Calm() { typeof(Crowd).GetField("wild", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, 0f); }
        static readonly string[] Made = { "Ground haze", "Motes", "Litter", "Drifting embers", "Smoke column", "Flags", "Pyro pot", "Bird" };
        static void Strip(Arena ar) { Object.DestroyImmediate(ar.GetComponent<Atmosphere>()); foreach (var x in ar.GetComponents<AudioSource>()) Object.DestroyImmediate(x); var l = new System.Collections.Generic.List<GameObject>(); foreach (Transform t in ar.transform) if (System.Array.IndexOf(Made, t.name) >= 0) l.Add(t.gameObject); foreach (var g in l) Object.DestroyImmediate(g); }
        /// <summary>Whole-frame time at 1080p. Draws one frame per editor tick, so Unity stays responsive and frees each frame's memory, and gives up after 40 seconds. Writes DevBridge/atmos_bench.txt when done.</summary>
        public static string Bench(string a)
        {
            if (Application.isPlaying) return "not in Play mode"; if (run != null) return "already running"; run = Benching(a.Split(',')); EditorApplication.update += Tick; return "running";
        }
        static System.Collections.IEnumerator run;
        static void Tick()
        {
            bool more; try { more = run.MoveNext(); } catch (System.Exception e) { File.WriteAllText("DevBridge/atmos_bench_error.txt", e.ToString()); Debug.Log("BENCH EXC " + e); more = false; } if (more) return; EditorApplication.update -= Tick; (run as System.IDisposable)?.Dispose(); run = null;
        }
        static System.Collections.IEnumerator Benching(string[] s)
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); bool fog = RenderSettings.fog; var cc = ChaseCamera.I; RenderTexture rt = null; Texture2D one = null; var b = new StringBuilder("BENCH "); float t0 = Time.realtimeSinceStartup;
            try
            {
                SceneManager.SetActiveScene(sc); Layers.Setup(); var ar = Make(s); var cam = Eye(ar); cam.enabled = false; rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; one = new Texture2D(1, 1, TextureFormat.RGB24, false); cam.targetTexture = rt; b.Append(ar.rig.name);
                double Frame() { var w = System.Diagnostics.Stopwatch.StartNew(); cam.Render(); RenderTexture.active = rt; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; return w.Elapsed.TotalMilliseconds; }
                for (int view = 0; view < 3; view++)
                {
                    Look(cam, ar, view); var off = new System.Collections.Generic.List<double>(); var on = new System.Collections.Generic.List<double>(); double step = 0; int steps = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        Atmosphere at = null; if (k % 2 == 1) { at = ar.gameObject.AddComponent<Atmosphere>(); at.Build(); }
                        for (int i = 0; i < 14; i++) { if (at) { var w = System.Diagnostics.Stopwatch.StartNew(); at.Step(.016f); step += w.Elapsed.TotalMilliseconds; steps++; } double ms = Frame(); if (i > 3) (at ? on : off).Add(ms); if (Time.realtimeSinceStartup - t0 > 40) { b.Append(" | gave up after 40 s, last frame " + ms.ToString("0.0") + " ms"); yield break; } yield return null; }
                        if (at) Strip(ar);
                    }
                    off.Sort(); on.Sort(); b.Append(" | view " + view + ": without " + off[off.Count / 2].ToString("0.00") + " ms, with " + on[on.Count / 2].ToString("0.00") + " ms, script " + (step / steps).ToString("0.000") + " ms");
                }
            }
            finally
            {
                File.WriteAllText("DevBridge/atmos_bench.txt", b + " | logging on: " + Debug.unityLogger.logEnabled); Debug.Log(b.ToString()); if (rt) rt.Release(); if (one) Object.DestroyImmediate(one); ChaseCamera.I = cc; RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true);
            }
        }
        public static string Soak(string a) { var s = a.Split(','); return In(() =>
        {
            var ar = Make(s); var cam = Eye(ar); Look(cam, ar, 1); var g = new GameObject("gm").AddComponent<GameManager>(); GameManager.I = g; g.arena = ar; g.phase = GameManager.Phase.Fight; var fx = new GameObject("FX").AddComponent<FX>(); typeof(FX).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(fx, null);
            int before = ar.GetComponentsInChildren<Collider>().Length, lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length; var at = ar.gameObject.AddComponent<Atmosphere>(); at.Build(); Calm(); var src = ar.GetComponents<AudioSource>(); var b = new StringBuilder(ar.rig.name + ", clips"); foreach (var x in src) b.Append(" " + (x.clip ? x.clip.name + " " + x.clip.length.ToString("0") + "s" : "-")); void Vol(string n) { b.Append("\n  " + n + ":"); foreach (var x in src) b.Append(" " + x.volume.ToString("0.00")); }
            for (int i = 0; i < 3600; i++) { if (i == 1800) { Vol("before the blast"); Crowd.Cheer(1); } if (i == 1810) Vol("just after"); if (i == 3500) { Vol("quiet again"); g.phase = GameManager.Phase.Over; } at.Step(.0166f); if (i > 1800 && i < 2200) { var f = typeof(Crowd).GetField("wild", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic); f.SetValue(null, Mathf.Max(0, (float)f.GetValue(null) - .0037f)); } }
            Vol("wrecked"); int low = 0; foreach (var t in ar.GetComponentsInChildren<Transform>()) if (t.name == "Pyro pot" && ar.track.Count > 0 && ar.OnTrack(t.position.x, t.position.z, 1)) low++;
            b.Append("\n  colliders added " + (ar.GetComponentsInChildren<Collider>().Length - before) + ", lights added " + (Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length - lights) + ", things on the track " + low + ", particle systems " + ar.GetComponentsInChildren<ParticleSystem>().Length); return b.ToString();
        }); }
    }
}
