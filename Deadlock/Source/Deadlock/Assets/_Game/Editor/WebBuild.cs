using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Deadlock.Editor {
internal static class GameBuild {
    internal static string[] PrepareScenes(){
        VehicleAudit.Run();
        if(Resources.LoadAll<UpgradeDefinition>("Perks").Length!=41||Resources.LoadAll<AudioClip>("Sound").Length!=14)
            throw new Exception("Check the content catalog");
        var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        if(scenes.Length!=3||scenes.Any(s=>s.Contains("BrowserProbe")))throw new Exception("Invalid game scene list");
        return scenes;
    }
}
public static class WebBuild {
    [MenuItem("Deadlock/54 - Build Web development player")]
    public static void Development()=>Build(true);
    [MenuItem("Deadlock/55 - Build release Web player")]
    public static void Release()=>Build(false);
    public static void Build(bool development){
        FoundationCheck.Run();
        var scenes=GameBuild.PrepareScenes();
        string folder=development?"Builds/Development":"Builds/Web";
        var result=BuildPipeline.BuildPlayer(scenes,folder,BuildTarget.WebGL,development?BuildOptions.Development:BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded||!File.Exists(Path.Combine(folder,"index.html")))
            throw new Exception("Unity Web build failed. Review the Editor log.");
        if(!development){
            string zip="Builds/Deadlock-Web.zip";
            if(File.Exists(zip))File.Delete(zip);
            System.IO.Compression.ZipFile.CreateFromDirectory(folder,zip,System.IO.Compression.CompressionLevel.Fastest,false);
            using(var archive=System.IO.Compression.ZipFile.OpenRead(zip)){
                if(archive.GetEntry("index.html")==null||!archive.Entries.Any(e=>e.FullName.StartsWith("Build/")))
                    throw new Exception("Release archive is missing required Web files");
            }
            Directory.CreateDirectory("Logs");File.WriteAllText("Logs/Web-passed.txt","Web build completed at "+DateTime.UtcNow.ToString("O"));
        }
        Debug.Log($"Web build at {folder}, {result.summary.totalSize} bytes.");
    }
}
}
