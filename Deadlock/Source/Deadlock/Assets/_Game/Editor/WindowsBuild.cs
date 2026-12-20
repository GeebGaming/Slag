using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Deadlock.Editor
{
    public static class WindowsBuild
    {
        const string Output = "Builds/Windows";
        const string Executable = Output + "/Deadlock.exe";
        const string Marker = "Logs/Windows-passed.txt";
        const BuildTarget Target = BuildTarget.StandaloneWindows64;

        [MenuItem("Deadlock/Build Windows x64 player")]
        public static void Release()
        {
            Directory.CreateDirectory("Logs");
            File.Delete(Marker);
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, Target))
                throw new InvalidOperationException("Install the Windows player module for this Unity Editor.");
            if (EditorUserBuildSettings.activeBuildTarget != Target)
                throw new InvalidOperationException("Switch to Windows x64 in File > Build Profiles and retry.");

            FoundationCheck.ValidateProject();
            var scenes = GameBuild.PrepareScenes();
            Directory.CreateDirectory(Output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                targetGroup = BuildTargetGroup.Standalone,
                target = Target,
                subtarget = (int)StandaloneBuildSubtarget.Player,
                locationPathName = Executable,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors > 0)
                throw new InvalidOperationException("Unity could not build the Windows player. Check the Editor log.");
            VerifyOutput(Output);
            File.WriteAllText(Marker, "PASS Windows x64 | " + Application.unityVersion + " | " +
                DateTime.UtcNow.ToString("O") + Environment.NewLine);
            Debug.Log($"Built {Executable} with its runtime and game data ({report.summary.totalSize} bytes).");
        }

        internal static void VerifyOutput(string folder)
        {
            // Verify both the launcher and the player library are AMD64 binaries.
            foreach (string file in new[] { "Deadlock.exe", "UnityPlayer.dll" })
            {
                using var stream = File.OpenRead(Path.Combine(folder, file));
                using var reader = new BinaryReader(stream);
                if (stream.Length < 64 || reader.ReadUInt16() != 0x5A4D)
                    throw new InvalidDataException("Invalid Windows binary " + file);
                stream.Position = 0x3c;
                stream.Position = reader.ReadUInt32();
                if (reader.ReadUInt32() != 0x00004550 || reader.ReadUInt16() != 0x8664)
                    throw new InvalidDataException("Expected a Windows x64 build of " + file);
            }

            var data = Path.Combine(folder, "Deadlock_Data");
            if (!Directory.Exists(data) || Directory.GetFiles(data).Length == 0)
                throw new InvalidDataException("Deadlock_Data is missing or empty.");
            bool mono = Directory.Exists(Path.Combine(folder, "MonoBleedingEdge")) &&
                File.Exists(Path.Combine(data, "Managed", "Deadlock.Runtime.dll"));
            if (!mono && !File.Exists(Path.Combine(folder, "GameAssembly.dll")))
                throw new InvalidDataException("The Windows scripting runtime is missing.");
        }
    }
}
