using System.Text;
using UnityEditor;
using UnityEngine;

namespace CrashCrew.EditorTools
{
    /// <summary>Import settings for the boss mech (Resources/Mech): legacy animation so the clips play by name with no controller asset,
    /// looping run clips, no imported materials (the game paints it from the palette texture), and a crisp palette.
    /// Dev bridge: call CrashCrew.EditorTools.MechImport.Setup x</summary>
    public static class MechImport
    {
        public static string Setup(string a)
        {
            var b = new StringBuilder();
            var tex = (TextureImporter)AssetImporter.GetAtPath("Assets/CrashCrew/Resources/Mech/aap64.png");
            if (tex) { tex.filterMode = FilterMode.Point; tex.mipmapEnabled = false; tex.textureCompression = TextureImporterCompression.Uncompressed; tex.wrapMode = TextureWrapMode.Clamp; tex.sRGBTexture = true; tex.SaveAndReimport(); }
            foreach (var name in new[] { "Mech", "Weapons" })
            {
                string path = "Assets/CrashCrew/Resources/Mech/" + name + ".fbx"; var m = (ModelImporter)AssetImporter.GetAtPath(path); if (!m) { b.AppendLine("missing " + path); continue; }
                m.materialImportMode = ModelImporterMaterialImportMode.None; m.importCameras = false; m.importLights = false; m.isReadable = false;
                if (name == "Mech")
                {
                    m.animationType = ModelImporterAnimationType.Legacy; m.importAnimation = true; m.SaveAndReimport();
                    var clips = m.defaultClipAnimations; foreach (var c in clips) { bool loop = c.name.Contains("loop") || c.name.Contains("Stand"); c.loopTime = loop; c.wrapMode = loop ? WrapMode.Loop : WrapMode.Once; }
                    m.clipAnimations = clips;
                }
                else { m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; }
                m.SaveAndReimport();
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path); b.AppendLine(name + ": scale " + m.globalScale + ", file scale " + m.fileScale);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh; var bb = r.bounds;
                    b.AppendLine("  renderer " + r.name + " (" + r.GetType().Name + ") tris " + (mesh ? mesh.triangles.Length / 3 : 0) + " submeshes " + (mesh ? mesh.subMeshCount : 0) + " bounds c" + bb.center.ToString("0.00") + " size" + bb.size.ToString("0.00") + " uv0 " + (mesh && mesh.uv.Length > 0));
                }
                var t = go.GetComponentsInChildren<Transform>(true); var sb = new StringBuilder("  transforms:"); foreach (var x in t) sb.Append(" " + x.name + "@" + x.position.ToString("0.00")); b.AppendLine(sb.ToString());
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(path)) if (c is AnimationClip ac && !ac.name.StartsWith("__")) b.AppendLine("  clip '" + ac.name + "' " + ac.length.ToString("0.00") + "s legacy " + ac.legacy + " wrap " + ac.wrapMode);
                var an = go.GetComponent<Animation>(); if (an) b.AppendLine("  Animation component, default clip " + (an.clip ? an.clip.name : "none"));
            }
            return b.ToString();
        }
    }
}

namespace CrashCrew.EditorTools
{
    /// <summary>
    /// Makes the mech's run cycles run in place. In the original file the "Root" bone slides 0.06 units (14 m at boss scale) over each
    /// one-second loop and jumps back when the loop restarts. In game the mech moves itself, so that slide showed up as the model
    /// rubberbanding ahead of the boss and snapping back. On import the Root bone's position is held still; everything else
    /// (the leg swing, the hip bob) is kept.
    /// </summary>
    public class MechClipFix : AssetPostprocessor
    {
        public override uint GetVersion() { return 2; }
        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!assetPath.EndsWith("Resources/Mech/Mech.fbx")) return;
            foreach (var bind in AnimationUtility.GetCurveBindings(clip))
            {
                if (!bind.path.EndsWith("Root") || !bind.propertyName.StartsWith("m_LocalPosition")) continue;
                var cv = AnimationUtility.GetEditorCurve(clip, bind); if (cv == null || cv.length == 0) continue;
                AnimationUtility.SetEditorCurve(clip, bind, AnimationCurve.Constant(0, Mathf.Max(clip.length, 1e-3f), cv.keys[0].value));
            }
        }
    }
}
