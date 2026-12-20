
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

// Development-only: lets test commands be dropped into <project>/DevBridge/cmd.txt. Safe to delete.
[InitializeOnLoad]
public static class DevBridge
{
    static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../DevBridge"));
    static double next;
    static readonly object gate = new object();

    static DevBridge()
    {
        if (AssetDatabase.IsAssetImportWorkerProcess()) return;
        Directory.CreateDirectory(Dir);
        EditorApplication.update += Tick;
        Application.logMessageReceivedThreaded += OnLog;
        CompilationPipeline.compilationStarted += _ => Write("compile.txt", "STARTED\n", false);
        CompilationPipeline.assemblyCompilationFinished += (asm, msgs) =>
        {
            foreach (var m in msgs)
                if (m.type == CompilerMessageType.Error || m.message.Contains("Assets")) Write("compile.txt", m.type + ": " + m.message + "\n", true);
        };
        CompilationPipeline.compilationFinished += _ => Write("compile.txt", "FINISHED\n", true);
        Write("log.txt", "--- domain loaded " + DateTime.Now + "\n", true);
    }

    static void Write(string f, string s, bool append)
    {
        lock (gate) { try { if (append) File.AppendAllText(Path.Combine(Dir, f), s); else File.WriteAllText(Path.Combine(Dir, f), s); } catch { } }
    }

    static void OnLog(string msg, string stack, LogType t)
    {
        Write("log.txt", "[" + t + "] " + msg + "\n" + (t == LogType.Log || t == LogType.Warning ? "" : stack + "\n"), true);
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 0.25;
        Write("status.txt", DateTime.Now.ToString("HH:mm:ss") + " playing=" + EditorApplication.isPlaying + " compiling=" + EditorApplication.isCompiling + " updating=" + EditorApplication.isUpdating + " t=" + Time.time + "\n", false);
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string cmd = Path.Combine(Dir, "cmd.txt");
        if (!File.Exists(cmd)) return;
        string[] lines;
        try { lines = File.ReadAllLines(cmd); File.Delete(cmd); } catch { return; }
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            Write("log.txt", "> " + line + "\n", true);
            try
            {
                if (line == "refresh") AssetDatabase.Refresh();
                else if (line == "play") { EditorApplication.isPlaying = true; EditorApplication.isPaused = false; }
                else if (line == "unpause") EditorApplication.isPaused = false;
                else if (line == "stop") EditorApplication.isPlaying = false;
                else if (line.StartsWith("call "))
                {
                    var p = line.Substring(5).Split(new[] { ' ' }, 2);
                    int dot = p[0].LastIndexOf('.');
                    string tn = p[0].Substring(0, dot), mn = p[0].Substring(dot + 1);
                    MethodInfo mi = null;
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        var ty = a.GetType(tn); if (ty == null) continue;
                        mi = ty.GetMethod(mn, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); break;
                    }
                    if (mi == null) Write("log.txt", "no method\n", true);
                    else
                    {
                        var r = mi.Invoke(null, mi.GetParameters().Length == 0 ? null : new object[] { p.Length > 1 ? p[1] : "" });
                        Write("log.txt", "= " + r + "\n", true);
                    }
                }
            }
            catch (Exception e) { Write("log.txt", "EXC " + (e.InnerException ?? e) + "\n", true); }
        }
    }
}
