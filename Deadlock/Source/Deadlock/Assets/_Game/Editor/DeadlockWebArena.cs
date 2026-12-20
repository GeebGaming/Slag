using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Deadlock.Editor
{
    // The merged game runs in the browser. This tool edits a copy of its bundle
    // and leaves both the original Unity scenes and Player/dist untouched.
    public sealed class DeadlockWebArena : EditorWindow
    {
        private enum Layout { Hybrid, Foundry, Park, Salvage }
        private enum Size { Compact, Standard, Large }
        private enum Ramps { Off, Street, Extreme }

        [SerializeField] private Layout layout;
        [SerializeField] private Size size;
        [SerializeField] private Ramps ramps = Ramps.Street;
        [SerializeField] private bool pads = true;
        [SerializeField] private bool gates = true;

        [Serializable]
        private sealed class Course
        {
            public string layout;
            public string size;
            public int ramps;
            public bool pads;
            public bool gates;
        }

        [MenuItem("Deadlock/Merged game/Arena setup")]
        public static void Open()
        {
            var window = GetWindow<DeadlockWebArena>("Arena setup");
            window.minSize = new Vector2(355, 350);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Merged browser game", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Set the starting arena for the browser game. Preview exports a copy and opens it in your default browser. Unity Play Mode and native builds use the original scenes.",
                MessageType.Info);
            EditorGUILayout.Space();
            layout = (Layout)EditorGUILayout.EnumPopup("Layout", layout);
            size = (Size)EditorGUILayout.EnumPopup("Arena size", size);
            ramps = (Ramps)EditorGUILayout.EnumPopup("Ramps", ramps);
            pads = EditorGUILayout.Toggle("Boost pads", pads);
            gates = EditorGUILayout.Toggle("Stunt rings", gates);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Each export replaces index.html and Notices.txt in Builds/Merged. The jam ZIP contains both files at its root.",
                MessageType.None);

            if (GUILayout.Button("Preview in browser", GUILayout.Height(28))) Run(true, false);
            if (GUILayout.Button("Export browser files")) Run(false, false);
            if (GUILayout.Button("Export jam ZIP")) Run(false, true);
        }

        private void Run(bool preview, bool zip)
        {
            try
            {
                string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string output = Export(project, zip);
                Debug.Log("Merged game exported to " + output);
                if (preview) Application.OpenURL(new Uri(output).AbsoluteUri);
                else EditorUtility.RevealInFinder(output);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Arena export failed", error.Message, "Close");
            }
        }

        private string Export(string project, bool zip)
        {
            const string marker = "/*ARENA_DEFAULTS*/null";
            string source = Path.GetFullPath(Path.Combine(project, "..", "Player", "dist"));
            string page = Path.Combine(source, "index.html");
            string notices = Path.Combine(source, "Notices.txt");
            if (!File.Exists(page) || !File.Exists(notices))
                throw new FileNotFoundException(
                    "Keep Player beside the Unity project. Both index.html and Notices.txt are required in " + source);

            string template = File.ReadAllText(page);
            int position = template.IndexOf(marker, StringComparison.Ordinal);
            if (position < 0 || position != template.LastIndexOf(marker, StringComparison.Ordinal))
                throw new InvalidDataException(
                    "Expected one arena defaults marker in " + page + ". Restore the original merged Player/dist bundle.");

            var course = new Course
            {
                layout = layout.ToString().ToLowerInvariant(),
                size = size.ToString().ToLowerInvariant(),
                ramps = (int)ramps,
                pads = pads,
                gates = gates
            };
            string builds = Path.Combine(project, "Builds");
            string folder = Path.Combine(builds, "Merged");
            Directory.CreateDirectory(folder);
            string index = Path.Combine(folder, "index.html");
            string credits = Path.Combine(folder, "Notices.txt");
            File.Copy(notices, credits, true);
            File.WriteAllText(index, template.Replace(marker, JsonUtility.ToJson(course)), new UTF8Encoding(false));
            if (!zip) return index;

            // Only include the two known distribution files, even if someone
            // has added screenshots or older builds to the output directory.
            string package = Path.Combine(builds, "Deadlock-Merged.zip");
            using (var file = File.Create(package))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(index, "index.html");
                archive.CreateEntryFromFile(credits, "Notices.txt");
            }
            return package;
        }
    }
}
