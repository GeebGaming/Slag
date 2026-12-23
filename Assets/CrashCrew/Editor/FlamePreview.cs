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
    /// <summary>One big and one small explosion, burning wreckage, a ground fire, a flamethrower, a turbo jet and the intro's fires, at four moments (columns) from above, from the chase view and up close (rows): DevBridge/flames.jpg.</summary>
    public static class FlamePreview
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        [MenuItem("Crash Crew/Preview Flames")] static void Menu() { Run(); }
        /// <summary>An explosion next to parked cars at four moments (columns): by day and by night, each from the chase view and from above (rows): DevBridge/blast.jpg.</summary>
        [MenuItem("Crash Crew/Preview Explosions")] static void Menu2() { Blast(); }
        public static string Blast()
        {
            const int W = 800, H = 450; var home = SceneManager.GetActiveScene(); var was = ChaseCamera.I; var state = Random.state; var sheet = new Texture2D(W * 4, H * 4, TextureFormat.RGB24, false); var T = GameTuning.I;
            for (int m = 0; m < 2; m++)
            {
                var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
                try
                {
                    Random.InitState(11); var ar = Arena.Build(m); var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = ar.rig.Grade(); FX.Rig = ar.rig;
                    var fx = new GameObject("FX").AddComponent<FX>(); if (fx.GetComponentsInChildren<ParticleSystem>().Length == 0) typeof(FX).GetMethod("Awake", F).Invoke(fx, null); var fly = typeof(FX).GetMethod("Fly", F); var burn = typeof(FX).GetMethod("Burn", F);
                    var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 58; cam.farClipPlane = 900; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam;
                    var o = new Vector3(0, 0, -50); if (Physics.Raycast(o + Vector3.up * 30, Vector3.down, out var g, 60, 1)) o = g.point; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.transform.position = o + new Vector3(0, 6, -24);
                    for (int i = 0; i < 3; i++) Vehicle.Spawn(T.vehicles[i], GameTuning.Paints[i], o + new Vector3(i == 0 ? -9 : i == 1 ? 9 : -3, .05f, i == 2 ? -9 : 1), Quaternion.Euler(0, 40 + i * 70, 0), "x", false, new Mods(), 200, 1, PackModel.Kit[i]);
                    foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(.02f, false, true, false);
                    FX.Explosion(o + new Vector3(0, 1, 2), 7, null); FX.Explosion(o + new Vector3(17, 1, 8), 2.4f, null); float[] shots = { .08f, .35f, .8f, 1.7f }; int s = 0; const float dt = .02f;
                    for (float t = dt; s < shots.Length; t += dt)
                    {
                        fly.Invoke(fx, new object[] { dt }); burn.Invoke(fx, new object[] { dt }); foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false); if (t < shots[s]) continue;
                        for (int v = 0; v < 2; v++) { cam.transform.position = o + (v == 0 ? new Vector3(0, 6, -19) : new Vector3(0, 30, -14)); cam.transform.LookAt(o + (v == 0 ? new Vector3(0, 4, 0) : new Vector3(0, 0, 1))); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), s * W, (3 - m * 2 - v) * H); RenderTexture.active = null; }
                        s++;
                    }
                    cam.targetTexture = null; rt.Release();
                }
                finally { FX.Rig = null; Random.state = state; ChaseCamera.I = was; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            }
            Shader.SetGlobalVectorArray("_BlastCol", new Vector4[3]); sheet.Apply(); Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/blast.jpg", sheet.EncodeToJPG(90)); Object.DestroyImmediate(sheet); return "flames";
        }
        /// <summary>Every car from behind, with its turbo lit: DevBridge/rears.jpg.</summary>
        public static string Rears()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog; const int W = 480, H = 400; var T = GameTuning.I; int n = T.vehicles.Length, cars = n + PackModel.Kit.Length;
            try
            {
                RenderSettings.fog = false; var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2; sun.transform.rotation = Quaternion.Euler(35, 20, 0); var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.2f, .22f, .25f); cam.fieldOfView = 30; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; var sheet = new Texture2D(W * 4, H * ((cars + 3) / 4), TextureFormat.RGB24, false); string log = "";
                for (int c = 0; c < cars; c++)
                {
                    int d = c < n ? c : c - n, kit = c < n ? -1 : PackModel.Kit[c - n]; var root = new GameObject("car").transform; root.position = Vector3.right * 60 * c; var rig = PackModel.BuildVehicle(T.vehicles[d], root, PackModel.Mat(T.vehicles[d].hullHex, GameTuning.Paints[d % 6]), kit); log += c + " " + T.vehicles[d].name + " kit " + kit + " min " + rig.bounds.min + " max " + rig.bounds.max + "\n";
                    new Exhaust(rig, false).Set(true, 1); cam.transform.position = root.position + new Vector3(2.6f, 3, -10.5f); cam.transform.LookAt(root.position + new Vector3(0, .7f, -2.4f)); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), c % 4 * W, ((cars + 3) / 4 - 1 - c / 4) * H); RenderTexture.active = null;
                }
                sheet.Apply(); File.WriteAllBytes("DevBridge/rears.jpg", sheet.EncodeToJPG(92)); File.WriteAllText("DevBridge/rears.txt", log); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(sheet); return "flames";
            }
            finally { RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }
        /// <summary>Removes the empty objects a film started outside Play mode leaves behind.</summary>
        public static string Tidy() { int n = 0; foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "Film" && g.transform.childCount == 0 && g.GetComponents<Component>().Length == 1) { Object.DestroyImmediate(g); n++; } return "tidied " + n + " dirty=" + SceneManager.GetActiveScene().isDirty; }
        public static string Run()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); var was = ChaseCamera.I; var state = Random.state; const int W = 800, H = 450;
            try
            {
                Random.InitState(11); var ar = Arena.Build(0); var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = ar.rig.Grade();
                var fx = new GameObject("FX").AddComponent<FX>(); if (fx.GetComponentsInChildren<ParticleSystem>().Length == 0) typeof(FX).GetMethod("Awake", F).Invoke(fx, null); var fly = typeof(FX).GetMethod("Fly", F);
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 52; cam.farClipPlane = 900; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam;
                var o = new Vector3(0, 0, -50); if (Physics.Raycast(o + Vector3.up * 30, Vector3.down, out var g, 60, 1)) o = g.point;
                Geo.Obj("Intro fire", Geo.Flames(false), Assets.Flame(4), null, o + new Vector3(-9, 1, -5), Quaternion.identity).transform.localScale = new Vector3(1.2f, 1.8f, 1.2f); Geo.Obj("Intro fireball", Geo.Flames(true), Assets.Blast(4.5f), null, o + new Vector3(-6, 1.4f, -5), Quaternion.identity).transform.localScale = Vector3.one * 2.4f;
                var sheet = new Texture2D(W * 4, H * 3, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.transform.position = o + new Vector3(0, 9, -20);
                foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(.02f, false, true, false); /* the first tick throws away anything emitted before it */
                FX.Explosion(o + new Vector3(3, 1, 3), 7, null); FX.Explosion(o + new Vector3(-7, 1, 3), 2.4f, null); float[] shots = { .12f, .4f, .8f, 1.4f }; int s = 0; const float dt = .02f;
                for (float t = dt; s < shots.Length; t += dt)
                {
                    fly.Invoke(fx, new object[] { dt }); typeof(FX).GetMethod("Burn", F).Invoke(fx, new object[] { dt }); if (Random.value < .5f) { var c = Random.insideUnitCircle * 1.6f; FX.Flame(o + new Vector3(-2 + c.x, .3f, -5 + c.y), Random.Range(1f, 2.1f), Vector3.up * 3, .5f); }
                    FX.Flame(o + new Vector3(4, 1.2f, -6), Random.Range(1.1f, 1.9f), (Vector3.right + Random.insideUnitSphere * .09f) * 32, .5f); FX.Flame(o + new Vector3(2, .7f, -8), .7f, Vector3.left * 7, .12f, true, Vector3.left);
                    foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false); if (t < shots[s]) continue;
                    for (int v = 0; v < 3; v++)
                    {
                        cam.transform.position = o + (v == 0 ? new Vector3(0, 27, -9) : v == 1 ? new Vector3(0, 5, -21) : new Vector3(-5, 2.2f, -11.5f)); cam.transform.LookAt(o + (v == 0 ? new Vector3(0, 0, -1) : v == 1 ? new Vector3(0, 2, 0) : new Vector3(-1.5f, 1.6f, 0)));
                        cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), s * W, (2 - v) * H); RenderTexture.active = null;
                    }
                    s++;
                }
                sheet.Apply(); Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/flames.jpg", sheet.EncodeToJPG(90)); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(sheet); return "flames";
            }
            finally { Random.state = state; ChaseCamera.I = was; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
