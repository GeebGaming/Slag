using UnityEditor;
using UnityEditor.Build.Reporting;
using System;

namespace Deadlock.Editor {
public static class WebProbeBuild {
    [MenuItem("Deadlock/02 - Build browser probe")]
    public static void Run(){
        FoundationCheck.Run();
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/_Game/Scenes/BrowserProbe.unity"},"Builds/Probe",BuildTarget.WebGL,BuildOptions.Development);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
    }
}
}
