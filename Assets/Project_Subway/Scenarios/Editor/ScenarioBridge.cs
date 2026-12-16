// 개발 보조용 (시나리오 작업 전용): Temp/ScenarioBridge/cmd.txt 에 명령을 쓰면 에디터가 실행하고 out.txt 에 결과를 남긴다.
// 명령: build | refresh | capture
// 게임 동작과 무관하며 필요 없으면 지워도 된다.
using System;
using System.IO;
using UnityEditor;

namespace SubwayVR.Scenarios.EditorTools
{
    [InitializeOnLoad]
    static class ScenarioBridge
    {
        const string Dir = "Temp/ScenarioBridge/";
        static double next;

        static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();

        static void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            string saved = SessionState.GetString("ScenarioBridge.setup", "");
            if (string.IsNullOrEmpty(saved)) return;
            var list = new System.Collections.Generic.List<UnityEditor.SceneManagement.SceneSetup>();
            foreach (var e in saved.Split('|'))
            {
                var p = e.Split(',');
                if (p.Length == 3 && !string.IsNullOrEmpty(p[0])) list.Add(new UnityEditor.SceneManagement.SceneSetup { path = p[0], isLoaded = bool.Parse(p[1]), isActive = bool.Parse(p[2]) });
            }
            if (list.Count > 0) UnityEditor.SceneManagement.EditorSceneManager.RestoreSceneManagerSetup(list.ToArray());
            SessionState.EraseString("ScenarioBridge.setup");
        }

        static ScenarioBridge()
        {
            UnityEngine.Application.logMessageReceived += (m, st, t) =>
            {
                if (t == UnityEngine.LogType.Log && !m.StartsWith("[SubwayVR]")) return;
                lock (log) log.AppendLine($"[{t}] {m}" + (t == UnityEngine.LogType.Exception || t == UnityEngine.LogType.Error ? "\n" + st : ""));
            };
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "alive.txt", DateTime.Now.ToString("HH:mm:ss") + " compiled");
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1;
            string f = Dir + "cmd.txt";
            if (!File.Exists(f) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string cmd = File.ReadAllText(f).Trim();
            File.Delete(f);
            string result;
            try
            {
                if (cmd.StartsWith("playtest "))
                {
                    var setup = UnityEditor.SceneManagement.EditorSceneManager.GetSceneManagerSetup();
                    SessionState.SetString("ScenarioBridge.setup", string.Join("|", System.Linq.Enumerable.Select(setup, x => x.path + "," + x.isLoaded + "," + x.isActive)));
                    if (System.Linq.Enumerable.Any(setup, x => UnityEngine.SceneManagement.SceneManager.GetSceneByPath(x.path).isDirty))
                        throw new Exception("열린 씬에 저장 안 된 변경이 있어 테스트를 건너뜀");
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cmd.Substring(9).Trim());
                    lock (log) log.Clear();
                    EditorApplication.isPlaying = true;
                    result = "playing";
                }
                else if (cmd == "stoptest")
                {
                    EditorApplication.isPlaying = false;
                    lock (log) result = "stopped\n" + log;
                    EditorApplication.delayCall += Restore;
                }
                else switch (cmd)
                {
                    case "build": result = ScenarioBuilder.BuildAll(); break;
                    case "refresh": AssetDatabase.Refresh(); result = "ok"; break;
                    case "capture": result = ScenarioPreview.CaptureAll(); break;
                    default: result = "unknown"; break;
                }
            }
            catch (Exception e) { result = "EXCEPTION " + e; }
            File.WriteAllText(Dir + "out.txt", DateTime.Now.ToString("HH:mm:ss") + " " + cmd + "\n" + result);
        }
    }
}
