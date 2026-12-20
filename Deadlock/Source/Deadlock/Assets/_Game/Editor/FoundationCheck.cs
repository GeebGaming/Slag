using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadlock.Editor
{
    // Runs after package resolution and script compilation. A thrown exception
    // makes -executeMethod return a nonzero exit code to automation.
    public static class FoundationCheck
    {
        private const string Root = "Assets/_Game/";
        private static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Deadlock 01: " + detail);
        }

        [MenuItem("Deadlock/01 - Validate Web foundation")]
        public static void Run()
        {
            string output = Path.GetFullPath("Logs/01-passed.txt");
            if (File.Exists(output)) File.Delete(output);
            Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL),
                "Install Web Build Support for this Editor version");
            Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL,
                "Select Web in File > Build Profiles, switch platform and retry");
            ValidateProject();

            var report = "PASS 01 | " + Application.unityVersion + " | Web | " +
                DateTime.UtcNow.ToString("O") + " | scenes, URP, input, TMP and physics layers";
            Directory.CreateDirectory("Logs");
            File.WriteAllText(output, report + Environment.NewLine);
            Debug.Log(report);
        }

        internal static void ValidateProject()
        {
            Require(!EditorUtility.scriptCompilationFailed, "C# compilation failed");
            string[] required = { "Bootstrap", "MainMenu", "Arena" };
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).ToArray();
            Require(scenes.Length >= 3, "Expected three enabled scenes");
            for (int i = 0; i < required.Length; ++i)
            {
                var path = Root + "Scenes/" + required[i] + ".unity";
                Require(scenes[i].path == path && AssetDatabase.LoadAssetAtPath<SceneAsset>(path),
                    "Missing or misplaced build scene " + path);
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    Require(scene.IsValid() && scene.isLoaded, "Could not load " + path);
                    var objects = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                    Require(objects.Any(t => t.GetComponent<Camera>()), "No camera in " + path);
                    Require(objects.Any(t => t.GetComponent<Light>()), "No light in " + path);
                    foreach (var t in objects)
                        Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0,
                            "Missing script in " + path + " on " + t.name);
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }

            var pipeline = GraphicsSettings.defaultRenderPipeline;
            Require(pipeline && pipeline.GetType().Name == "UniversalRenderPipelineAsset", "URP is missing");
            Require(AssetDatabase.GetAssetPath(pipeline) == Root + "Settings/Mobile_RPAsset.asset",
                "Unexpected default rendering preset");
            var actions = AssetDatabase.LoadMainAssetAtPath(Root + "Settings/InputSystem_Actions.inputactions");
            Require(actions && actions.GetType().Name == "InputActionAsset", "Input System import failed");
#if !ENABLE_INPUT_SYSTEM
            Require(false, "Enable Input System (New) under Player settings");
#endif
            var tmp = Resources.Load("TMP Settings");
            Require(tmp && tmp.GetType().Name == "TMP_Settings", "TMP essentials missing");
            var font = new SerializedObject(tmp).FindProperty("m_defaultFontAsset");
            Require(font != null && font.objectReferenceValue, "TMP default font is missing");

            string[] layers = { "Ground", "Cover", "Vehicle", "Projectile", "Pickup", "Wreck", "Decoration" };
            for (int i = 0; i < layers.Length; ++i)
                Require(LayerMask.NameToLayer(layers[i]) == 8 + i, "Missing layer " + layers[i]);
            Require(!Physics.GetIgnoreLayerCollision(9,10) && !Physics.GetIgnoreLayerCollision(9,11)
                && !Physics.GetIgnoreLayerCollision(10,12) && Physics.GetIgnoreLayerCollision(10,14)
                && Physics.GetIgnoreLayerCollision(11,12), "Unexpected layer collision matrix");
        }
    }
}
