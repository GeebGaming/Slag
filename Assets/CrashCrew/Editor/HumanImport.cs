using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Import settings for the intro's people (Resources/Humans, Kenney Mini Characters, CC0): legacy animation so clips play by
    /// name, looping idle/walk/run style clips, no imported materials (the intro paints them from colormap.png), crisp small texture.</summary>
    public class HumanImport : AssetPostprocessor
    {
        public override uint GetVersion() { return 1; }
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("Resources/Humans/")) return; var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None; m.importCameras = false; m.importLights = false; m.animationType = ModelImporterAnimationType.Legacy; m.importAnimation = true;
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Humans/")) return; var t = (TextureImporter)assetImporter; t.mipmapEnabled = false; t.filterMode = FilterMode.Point; t.maxTextureSize = 512; t.textureCompression = TextureImporterCompression.Uncompressed;
        }
        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!assetPath.Contains("Resources/Humans/")) return; string n = clip.name.ToLower();
            bool once = n.Contains("die") || n.Contains("death") || n.Contains("pick") || n.Contains("interact") || n.Contains("attack") || n.Contains("jump") || n.Contains("emote");
            clip.wrapMode = once ? WrapMode.ClampForever : WrapMode.Loop;
        }

        /// <summary>Batch mode: reimport and list every model's clips, bones and size to DevBridge/humans.txt.</summary>
        public static void Report()
        {
            AssetDatabase.ImportAsset("Assets/CrashCrew/Resources/Humans", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
            var b = new StringBuilder();
            foreach (var go in Resources.LoadAll<GameObject>("Humans"))
            {
                var r = go.GetComponentsInChildren<Renderer>(true); var bounds = new Bounds(); bool first = true; foreach (var x in r) { if (first) { bounds = x.bounds; first = false; } else bounds.Encapsulate(x.bounds); }
                var a = go.GetComponent<Animation>(); var clips = a ? a.Cast<AnimationState>().Select(s => s.clip.name + "(" + s.clip.length.ToString("0.00") + ")") : new string[0];
                b.AppendLine(go.name + "  size " + bounds.size.ToString("0.00") + " center " + bounds.center.ToString("0.00") + " renderers " + string.Join(",", r.Select(x => x.name + ":" + x.GetType().Name + ":" + (x is SkinnedMeshRenderer s ? s.sharedMesh.subMeshCount : x.GetComponent<MeshFilter>().sharedMesh.subMeshCount))));
                b.AppendLine("   clips: " + string.Join(", ", clips));
                if (go.name == "character-male-g") foreach (var t in go.GetComponentsInChildren<Transform>()) b.AppendLine("   bone " + t.name + " " + t.position.ToString("0.00"));
            }
            System.IO.File.WriteAllText("DevBridge/humans.txt", b.ToString());
        }
    }

    /// <summary>Voice lines for the intro (Resources/VO): mono Vorbis, so they stay small in the browser build.</summary>
    public class VoiceImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("Resources/VO/")) return; var a = (AudioImporter)assetImporter; a.forceToMono = true;
            var s = a.defaultSampleSettings; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .6f; s.loadType = AudioClipLoadType.CompressedInMemory; a.defaultSampleSettings = s;
        }
    }
}
