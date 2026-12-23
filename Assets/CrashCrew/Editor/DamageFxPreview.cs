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
    /// <summary>Cars at full, 70%, 45%, 25% and 8% armor, one mid hit-flash and one in its heal glow: DevBridge/damage_fx.jpg.</summary>
    public static class DamageFxPreview
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        [MenuItem("Crash Crew/Preview Damage And Heal Looks")] static void Menu() { Run(); }
        public static void Batch() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); Run(); }
        static void Run()
        {
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc);
            try
            {
                var ar = Arena.Build(0); var T = GameTuning.I; var post = new GameObject("Post").AddComponent<Volume>(); post.isGlobal = true; post.sharedProfile = ar.rig.Grade();
                var fx = new GameObject("FX").AddComponent<FX>(); typeof(FX).GetMethod("Awake", F).Invoke(fx, null);
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 52; cam.farClipPlane = 900; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; var cc = cam.gameObject.AddComponent<ChaseCamera>(); ChaseCamera.I = cc; cc.cam = cam;
                var o = new Vector3(0, 0, -50); float[] hp = { 1, .7f, .45f, .25f, .08f, .6f, .6f }; string log = "";
                for (int i = 0; i < hp.Length; i++)
                {
                    int c = i % 6; var p = o + new Vector3((i - 3) * 4.2f, .02f, i % 2 == 0 ? 0 : 3); if (Physics.Raycast(p + Vector3.up * 30, Vector3.down, out var h, 60, 1)) p = h.point;
                    var v = Vehicle.Spawn(T.vehicles[c], GameTuning.Paints[c], p, Quaternion.Euler(0, 160, 0), "x", false, new Mods(), 200, 1, PackModel.Kit[c]); v.Give((int)T.vehicles[c].weapon, 1);
                    v.health = v.maxHealth * hp[i]; int lost = hp[i] < .3f ? 3 : hp[i] < .5f ? 2 : hp[i] < .75f ? 1 : 0; if (lost > 0) v.Rough(hp[i] < .1f ? 3 : 0, lost > 1 ? 0b010001 : 0, lost > 2 ? 0b100010 : 0, lost * 4);
                    var tick = typeof(Vehicle).GetMethod("TickLook", F); tick.Invoke(v, new object[] { 0f }); typeof(Vehicle).GetField("wearShown", F).SetValue(v, -1f); tick.Invoke(v, new object[] { 0f });
                    if (i == 5) typeof(Vehicle).GetMethod("HitLook", F).Invoke(v, new object[] { 34f, v.Center + v.transform.right * 1.2f });
                    if (i == 6) typeof(Vehicle).GetMethod("HealLook", F).Invoke(v, new object[] { 40f });
                    if (i >= 5) tick.Invoke(v, new object[] { .02f });
                    for (int k = 0; k < 6; k++) typeof(Vehicle).GetMethod("DamageSmoke", F).Invoke(v, new object[] { .4f });
                    log += T.vehicles[c].name + " hp " + hp[i] + "\n";
                }
                foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(.6f, false, false, false);
                cam.transform.position = o + new Vector3(0, 7.5f, -21); cam.transform.LookAt(o + new Vector3(0, 1, 1.5f));
                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
                foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None)) if ((float)typeof(Vehicle).GetField("healT", F).GetValue(v) > 0) typeof(Vehicle).GetMethod("Aura", F).Invoke(v, new object[] { .9f });
                cam.Render(); foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None)) if ((float)typeof(Vehicle).GetField("healT", F).GetValue(v) > 0) typeof(Vehicle).GetMethod("Aura", F).Invoke(v, new object[] { .9f }); cam.Render();
                var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); RenderTexture.active = null;
                Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/damage_fx.jpg", t.EncodeToJPG(88)); File.WriteAllText("DevBridge/damage_fx.txt", log); rt.Release();
            }
            finally { foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
