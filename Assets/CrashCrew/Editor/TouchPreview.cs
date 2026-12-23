using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Renders the phone controls over the HUD at 1920x1080 without Play mode (DevBridge/touch_layout.jpg).</summary>
    public static class TouchPreview
    {
        [MenuItem("Crash Crew/Preview Touch Controls")] static void Menu() { Run(); }
        public static void Batch() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); Run(); }
        static void Run()
        {
            const int W = 1920, H = 1080; var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.35f, .4f, .45f);
            var go = new GameObject("Touch"); var tc = go.AddComponent<TouchControls>(); var f = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(TouchControls).GetMethod("Awake", f).Invoke(tc, null); typeof(TouchControls).GetMethod("Show", f).Invoke(tc, new object[] { true });
            GameObject hud = null; var hudType = typeof(HUD); var create = hudType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static);
            try { create?.Invoke(null, null); hud = HUD.I ? HUD.I.gameObject : null; if (hud) HUD.Show(true); } catch (System.Exception e) { Debug.LogWarning("HUD skipped: " + e.Message); }
            var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) { if (!c.isRootCanvas) continue; if (c.name == "Turn phone") { c.gameObject.SetActive(false); continue; } c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1; }
            Canvas.ForceUpdateCanvases(); cam.Render(); var t = new Texture2D(W, H, TextureFormat.RGB24, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = null;
            Directory.CreateDirectory("DevBridge"); File.WriteAllBytes("DevBridge/touch_layout.jpg", t.EncodeToJPG(85));
            Object.DestroyImmediate(t); rt.Release(); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(go); if (hud) Object.DestroyImmediate(hud);
        }
    }
}
