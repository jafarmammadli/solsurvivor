// Editor-only test helper (not part of any build).
// It lets the AI assistant test the game without touching your mouse:
//   - watches <project>/DevBridge/cmd.txt for simple commands (refresh, play, stop, shot <name>, game)
//   - writes compile errors and Console messages to <project>/DevBridge/log.txt
//   - writes the Editor state to <project>/DevBridge/status.txt
// Safe to delete this whole "Editor" folder when you no longer need it.
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace AstroScout.DevTools
{
    [InitializeOnLoad]
    static class DevBridge
    {
        static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "DevBridge"));
        static readonly object Gate = new object();
        static double nextPoll, nextBeat;
        static int errors;

        static string LogPath { get { return Path.Combine(Dir, "log.txt"); } }

        static DevBridge()
        {
            try { Directory.CreateDirectory(Path.Combine(Dir, "shots")); } catch { }
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            CompilationPipeline.compilationStarted -= OnCompileStarted; CompilationPipeline.compilationStarted += OnCompileStarted;
            CompilationPipeline.assemblyCompilationFinished -= OnAssemblyFinished; CompilationPipeline.assemblyCompilationFinished += OnAssemblyFinished;
            CompilationPipeline.compilationFinished -= OnCompileFinished; CompilationPipeline.compilationFinished += OnCompileFinished;
            Application.logMessageReceivedThreaded -= OnLog; Application.logMessageReceivedThreaded += OnLog;
            EditorApplication.playModeStateChanged -= OnPlayMode; EditorApplication.playModeStateChanged += OnPlayMode;
            Append("BRIDGE loaded");
            Beat();
        }

        static void Tick()
        {
            double t = EditorApplication.timeSinceStartup;
            if (t >= nextBeat) { nextBeat = t + 2; Beat(); }
            if (t < nextPoll) return;
            nextPoll = t + 0.25;
            string cmdPath = Path.Combine(Dir, "cmd.txt");
            if (!File.Exists(cmdPath)) return;
            string[] lines;
            try { lines = File.ReadAllLines(cmdPath); File.Delete(cmdPath); }
            catch (Exception e) { Append("BRIDGE cmd read failed: " + e.Message); return; }
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length > 0) Run(line);
            }
        }

        static void Run(string line)
        {
            Append("CMD " + line);
            var parts = line.Split(new[] { ' ' }, 2);
            string op = parts[0].ToLowerInvariant();
            string arg = parts.Length > 1 ? parts[1].Trim() : "";
            try
            {
                switch (op)
                {
                    case "refresh": AssetDatabase.Refresh(); break;
                    case "compile": CompilationPipeline.RequestScriptCompilation(); break;
                    case "play": if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true; break;
                    case "stop": if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; break;
                    case "pause": EditorApplication.isPaused = arg != "off"; break;
                    case "game": EditorApplication.ExecuteMenuItem("Window/General/Game"); break;
                    case "shot":
                        {
                            string name = arg.Length > 0 ? arg : DateTime.Now.ToString("HHmmss");
                            string path = Path.Combine(Dir, "shots", name + ".png");
                            ScreenCapture.CaptureScreenshot(path);
                            Append("SHOT requested " + name);
                            break;
                        }
                    case "clear": lock (Gate) File.WriteAllText(LogPath, ""); break;
                    case "status": Beat(); break;
                    default: Append("BRIDGE unknown command: " + op); break;
                }
            }
            catch (Exception e) { Append("BRIDGE command failed: " + e.Message); }
        }

        static void OnPlayMode(PlayModeStateChange s) { Append("PLAYMODE " + s); Beat(); }

        static void OnCompileStarted(object ctx) { errors = 0; Append("COMPILE started"); WriteStatus("compiling"); }

        static void OnAssemblyFinished(string asm, CompilerMessage[] msgs)
        {
            var sb = new StringBuilder();
            foreach (var m in msgs)
            {
                if (m.type == CompilerMessageType.Error) { errors++; sb.Append("COMPILE ERROR ").Append(m.message).Append('\n'); }
                else if (m.type == CompilerMessageType.Warning && m.message.IndexOf("AstroScout", StringComparison.Ordinal) >= 0)
                    sb.Append("COMPILE warning ").Append(m.message).Append('\n');
            }
            if (sb.Length > 0) Append(sb.ToString().TrimEnd('\n'));
        }

        static void OnCompileFinished(object ctx) { Append("COMPILE finished errors=" + errors); Beat(); }

        static void OnLog(string msg, string stack, LogType type)
        {
            var sb = new StringBuilder();
            sb.Append(type == LogType.Log ? "LOG " : type.ToString().ToUpperInvariant() + " ").Append(msg);
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                if (!string.IsNullOrEmpty(stack))
                {
                    var lines = stack.Split('\n');
                    int n = 0;
                    for (int i = 0; i < lines.Length && n < 6; i++)
                    {
                        var l = lines[i].Trim();
                        if (l.Length == 0) continue;
                        sb.Append("\n    ").Append(l); n++;
                    }
                }
            }
            Append(sb.ToString());
        }

        static void Append(string s)
        {
            try
            {
                lock (Gate)
                {
                    var fi = new FileInfo(LogPath);
                    if (fi.Exists && fi.Length > 2000000) File.WriteAllText(LogPath, "");
                    File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\n");
                }
            }
            catch { }
        }

        static void Beat()
        {
            string state = EditorApplication.isCompiling ? "compiling"
                : EditorApplication.isPlaying ? (EditorApplication.isPaused ? "paused" : "playing") : "edit";
            WriteStatus(state);
        }

        static void WriteStatus(string state)
        {
            try
            {
                File.WriteAllText(Path.Combine(Dir, "status.txt"),
                    "state=" + state + "\nerrors=" + errors + "\ntime=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                    "\nfocused=" + UnityEditorInternal.InternalEditorUtility.isApplicationActive + "\n");
            }
            catch { }
        }
    }
}
