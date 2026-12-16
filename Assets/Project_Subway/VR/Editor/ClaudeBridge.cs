// 개발 보조용: 프로젝트 루트의 Temp/ClaudeBridge/cmd.txt 에 명령을 쓰면 에디터가 실행하고 out.txt 에 결과를 남깁니다.
// 명령: refresh | menu <메뉴 경로> | call <네임스페이스.클래스.메서드> | open <씬 경로> | play | stop
// 필요 없으면 이 파일을 지워도 게임 동작에는 영향이 없습니다.
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class ClaudeBridge
{
    const string Dir = "Temp/ClaudeBridge/";
    static double next;
    static readonly StringBuilder log = new StringBuilder();

    static ClaudeBridge()
    {
        Directory.CreateDirectory(Dir);
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Log && !m.StartsWith("[SubwayVR]")) return;
            lock (log) log.AppendLine($"[{t}] {m}" + (t == LogType.Exception || t == LogType.Error ? "\n" + st : ""));
        };
        File.WriteAllText(Dir + "alive.txt", DateTime.Now.ToString("HH:mm:ss") + " compiled");
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 1;
        string cmdFile = Dir + "cmd.txt";
        if (!File.Exists(cmdFile)) return;
        string cmd = File.ReadAllText(cmdFile).Trim();
        File.Delete(cmdFile);
        string result;
        lock (log) log.Clear();
        try { result = Run(cmd); }
        catch (Exception e) { result = "EXCEPTION " + e; }
        string logs;
        lock (log) logs = log.ToString();
        File.WriteAllText(Dir + "out.txt", DateTime.Now.ToString("HH:mm:ss") + " " + cmd + "\n" + result + "\n--- log ---\n" + logs);
    }

    static string Run(string cmd)
    {
        int sp = cmd.IndexOf(' ');
        string verb = sp < 0 ? cmd : cmd.Substring(0, sp), arg = sp < 0 ? "" : cmd.Substring(sp + 1).Trim();
        switch (verb)
        {
            case "refresh": AssetDatabase.Refresh(); return "ok";
            case "menu": return EditorApplication.ExecuteMenuItem(arg) ? "ok" : "menu not found";
            case "open": EditorSceneManager.OpenScene(arg); return "ok";
            case "save": EditorSceneManager.SaveOpenScenes(); return "ok";
            case "play": EditorApplication.isPlaying = true; return "ok";
            case "stop": EditorApplication.isPlaying = false; return "ok";
            case "call":
                int dot = arg.LastIndexOf('.');
                string typeName = arg.Substring(0, dot), method = arg.Substring(dot + 1);
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType(typeName);
                    if (t == null) continue;
                    var m = t.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (m == null) return "method not found";
                    return "ret: " + m.Invoke(null, null);
                }
                return "type not found";
        }
        return "unknown command";
    }
}
