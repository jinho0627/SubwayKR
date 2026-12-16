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

        static ScenarioBridge()
        {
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
                switch (cmd)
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
