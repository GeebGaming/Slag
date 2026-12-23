using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CrashCrew.EditorTools
{
    /// <summary>Scrubs the opening cutscene to a few moments and renders them, without Play mode. Writes DevBridge/intro_sheet_raw.jpg
    /// and DevBridge/intro_sheet.txt (time | shot | look | caption for each frame, left to right, top to bottom).</summary>
    public static class IntroPreview
    {
        [MenuItem("Crash Crew/Preview Intro Cutscene")] static void Menu() { Debug.Log(Run("")); }
        [MenuItem("Crash Crew/Preview Final Boss Cutscene")] static void Finale() { Debug.Log(Run("finale")); }
        [MenuItem("Crash Crew/Reset Intro (plays again on next launch)")] static void Reset() { Intro.Seen = false; Debug.Log("The intro will play on the next launch"); }

        /// <summary>Batch mode: open the game scene, then render the sheet.</summary>
        public static void Batch() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path); Debug.Log(Run(System.Environment.GetEnvironmentVariable("INTRO_TIMES") ?? "")); }

        /// <summary>Times separated by commas; "finale" (alone or before the times) renders the scene before the last fight instead of the opening.</summary>
        public static string Run(string a)
        {
            bool final = a != null && a.StartsWith("finale"); if (final) a = a.Substring(6).Trim();
            float[] times = { 3.5f, 9.3f, 15.5f, 19, 26, 33.6f, 39, 44, 52, 60, 66.5f, 73.5f, 87, 93.5f, 98.5f, 101, 106.2f, 108.9f, 111, 114, 117, 121.8f, 126, 130.5f, 133.5f, 136.5f, 140, 143.5f };
            if (final) times = new[] { 2, 6, 10.5f, 13, 16.5f, 20, 22.5f, 25, 28, 31, 34, 37, 37.8f, 39.4f, 42.5f, 45, 47.5f, 50, 55, 57.6f, 58.6f };
            if (!string.IsNullOrEmpty(a)) { var parts = a.Split(','); times = new float[parts.Length]; for (int i = 0; i < parts.Length; i++) times[i] = float.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture); }
            const int W = 640, H = 360, C = 4; int rows = (times.Length + C - 1) / C; var sheet = new Texture2D(W * C, H * rows, TextureFormat.RGB24, false); var info = new StringBuilder();
            var home = SceneManager.GetActiveScene(); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(sc); bool fog = RenderSettings.fog;
            try
            {
                Layers.Setup();
                var cam = new GameObject("Cam").AddComponent<Camera>(); cam.farClipPlane = 1800; cam.nearClipPlane = .2f; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var intro = new GameObject("Intro").AddComponent<Intro>(); intro.Setup(cam, true, 0, final); info.AppendLine("length " + intro.Length.ToString("0.0") + " s");
                for (int k = 0; k < times.Length; k++)
                {
                    string look = intro.LookAt(times[k]); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render();
                    var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), (k % C) * W, (rows - 1 - k / C) * H); RenderTexture.active = old; cam.targetTexture = null; rt.Release();
                    info.AppendLine(times[k].ToString("0.0") + "|" + intro.ShotAt(times[k]) + "|" + look + "|" + intro.CaptionAt(times[k]));
                }
            }
            finally { RenderSettings.fog = fog; foreach (var r in sc.GetRootGameObjects()) Object.DestroyImmediate(r); SceneManager.SetActiveScene(home); EditorSceneManager.CloseScene(sc, true); }
            sheet.Apply(); Directory.CreateDirectory("DevBridge"); File.WriteAllBytes(final ? "DevBridge/finale_sheet_raw.jpg" : "DevBridge/intro_sheet_raw.jpg", sheet.EncodeToJPG(88)); Object.DestroyImmediate(sheet); File.WriteAllText(final ? "DevBridge/finale_sheet.txt" : "DevBridge/intro_sheet.txt", info.ToString()); return info.ToString();
        }
    }
}
