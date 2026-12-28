using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlagBowl.EditorTools
{
    public class SlagBowlImport : AssetPostprocessor
    {
        /// <summary>Raise this after changing the rules below, so Unity applies them to files it already imported.</summary>
        public override uint GetVersion() { return 3; }
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("SlagBowl/Resources/")) return; var t = (TextureImporter)assetImporter; bool ui = assetPath.Contains("/ui_") || assetPath.Contains("/Icons/"), fx = assetPath.Contains("/fx_");
            t.alphaIsTransparency = ui || fx; t.mipmapEnabled = !ui; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = ui || fx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.anisoLevel = ui || fx ? 1 : 8; if (ui) t.textureCompression = TextureImporterCompression.Uncompressed;
            if (assetPath.Contains("/fx_firesheet")) { t.sRGBTexture = false; t.alphaIsTransparency = false; t.alphaSource = TextureImporterAlphaSource.None; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ; } /* heat, not colour */
            if (assetPath.Contains("/surf_")) { t.sRGBTexture = false; t.alphaIsTransparency = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.anisoLevel = 8; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.textureCompression = TextureImporterCompression.CompressedHQ; }
        }
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("SlagBowl/Resources/")) return; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool m = assetPath.Contains("music_"); s.loadType = m ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = m ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .7f; a.defaultSampleSettings = s; if (!m) a.forceToMono = true;
        }
    }

    public static class SlagBowlSetup
    {
        const string Root = "Assets/SlagBowl", ScenePath = Root + "/SlagBowl.unity";

        [InitializeOnLoadMethod]
        static void First() { if (!AssetDatabase.IsAssetImportWorkerProcess() && !File.Exists(ScenePath)) EditorApplication.update += Once; }
        static void Once() { if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return; EditorApplication.update -= Once; if (!File.Exists(ScenePath)) Setup(); }

        [MenuItem("Slag Bowl/Rebuild scene and materials")]
        public static void Setup()
        {
            Directory.CreateDirectory(Root + "/Resources/Materials"); var sh = Shader.Find("Universal Render Pipeline/Lit"); Mat("Lit", sh, false); Mat("LitEmissive", sh, true);
            if (!File.Exists(Root + "/Resources/GameTuning.asset")) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameTuning>(), Root + "/Resources/GameTuning.asset");
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var l = tm.FindProperty("layers"); l.GetArrayElementAtIndex(8).stringValue = "Vehicle"; l.GetArrayElementAtIndex(9).stringValue = "Debris"; l.GetArrayElementAtIndex(10).stringValue = "Blocker"; tm.ApplyModifiedPropertiesWithoutUndo();
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .004f; new GameObject("Slag Bowl").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(s, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }; AssetDatabase.SaveAssets(); Debug.Log("Slag Bowl is ready. Press Play.");
        }
        static void Mat(string n, Shader sh, bool em)
        {
            string p = Root + "/Resources/Materials/" + n + ".mat"; if (File.Exists(p)) return; var m = new Material(sh) { enableInstancing = true }; if (em) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", Color.white); } AssetDatabase.CreateAsset(m, p);
        }

        [MenuItem("Slag Bowl/Reset tuning to defaults")]
        public static void ResetTuning() { string p = Root + "/Resources/GameTuning.asset"; var fresh = ScriptableObject.CreateInstance<GameTuning>(); var old = AssetDatabase.LoadAssetAtPath<GameTuning>(p); if (old) { EditorUtility.CopySerialized(fresh, old); old.name = "GameTuning"; EditorUtility.SetDirty(old); } else AssetDatabase.CreateAsset(fresh, p); AssetDatabase.SaveAssets(); }

        [MenuItem("Slag Bowl/Open game scene")] static void Open() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath); }

        [MenuItem("Slag Bowl/Build Windows player")]
        public static void Build()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Builds/Windows/SlagBowl.exe", target = BuildTarget.StandaloneWindows64 }); Debug.Log("Build " + r.summary.result + ": " + r.summary.totalErrors + " errors, " + (r.summary.totalSize >> 20) + " MB");
        }
        [MenuItem("Slag Bowl/Reset player progress")] static void Reset() { PlayerPrefs.DeleteAll(); Debug.Log("Progress cleared."); }

        [MenuItem("Slag Bowl/Export vehicles as prefabs")]
        static void Export()
        {
            string dir = Root + "/Prefabs"; Directory.CreateDirectory(dir + "/Meshes"); AssetDatabase.Refresh();
            for (int i = 0; i < GameTuning.I.vehicles.Length; i++)
            {
                var d = GameTuning.I.vehicles[i]; var go = new GameObject(d.name); var src = PackModel.Mat(d.hullHex, GameTuning.Paints[GameTuning.StartPaint(i)]); var tex = Object.Instantiate(src.GetTexture("_BaseMap")); AssetDatabase.CreateAsset(tex, dir + "/Meshes/" + d.name + "_palette.asset"); var m = new Material(src); m.SetTexture("_BaseMap", tex); m.SetTexture("_EmissionMap", null); m.SetColor("_EmissionColor", Color.black); AssetDatabase.CreateAsset(m, dir + "/" + d.name + ".mat");
                var rig = PackModel.BuildVehicle(d, go.transform, m); PackModel.BuildWeapon(d.weapon, rig.socket, m); foreach (var f in go.GetComponentsInChildren<MeshFilter>()) { var c = Object.Instantiate(f.sharedMesh); AssetDatabase.CreateAsset(c, AssetDatabase.GenerateUniqueAssetPath(dir + "/Meshes/" + f.sharedMesh.name + ".asset")); f.sharedMesh = c; } PrefabUtility.SaveAsPrefabAsset(go, dir + "/" + d.name + ".prefab"); Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets(); Debug.Log("Vehicle prefabs written to " + dir);
        }
    }
}
