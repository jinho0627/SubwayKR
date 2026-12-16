// 개발 보조용 (시나리오 작업 전용): Temp/ScenarioBridge/cmd.txt 에 명령을 쓰면 에디터가 실행하고 out.txt 에 결과를 남긴다.
// 명령: build | refresh | capture
// 게임 동작과 무관하며 필요 없으면 지워도 된다.
using System;
using System.IO;
using System.Linq;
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
            EditorApplication.playModeStateChanged += st =>
            {
                if (st == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("ScenarioBridge.restore", false))
                {
                    SessionState.SetBool("ScenarioBridge.restore", false);
                    EditorApplication.delayCall += Restore;
                }
            };
        }

        // 플레이 중: 실제 XR 인터랙터로 소화기 잡기 → 핀 뽑기 → 분사, 인터폰 버튼 누르기를 순서대로 해 보고 결과를 test.txt 에 남긴다
        static string EquipTest()
        {
            var hands = UnityEngine.Object.FindObjectsByType<UnityEngine.MonoBehaviour>(UnityEngine.FindObjectsSortMode.None)
                .OfType<UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor>()
                .Where(h => ((UnityEngine.MonoBehaviour)h).isActiveAndEnabled && ((UnityEngine.MonoBehaviour)h).name.Contains("Near-Far")).ToList();
            var mgrX = hands.Count > 0 ? ((UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor)hands[0]).interactionManager : null;
            var fire = FireHazard.All.FirstOrDefault(f => f && !f.IsOut);
            var tools = UnityEngine.Object.FindObjectsByType<ExtinguisherTool>(UnityEngine.FindObjectsSortMode.None);
            var calls = UnityEngine.Object.FindObjectsByType<IntercomCall>(UnityEngine.FindObjectsSortMode.None);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"manager={(mgrX ? "ok" : "none")} hands={string.Join(",", hands.Select(h => ((UnityEngine.MonoBehaviour)h).name))} tools={tools.Length} intercoms={calls.Length} fire={(fire ? fire.fireId + " " + fire.intensity.ToString("F2") : "none")}");
            if (!mgrX || hands.Count == 0 || tools.Length == 0) return sb.ToString();
            var tool = fire ? tools.OrderBy(t => UnityEngine.Vector3.Distance(t.transform.position, fire.transform.position)).First() : tools[0];
            var grab = tool.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var h1 = hands[0];
            var h2 = hands.Count > 1 ? hands[1] : hands[0];
            double t0 = EditorApplication.timeSinceStartup;
            int step = 0;
            EditorApplication.CallbackFunction run = null;
            run = () =>
            {
                if (!EditorApplication.isPlaying) { EditorApplication.update -= run; return; }
                double t = EditorApplication.timeSinceStartup - t0;
                try
                {
                    if (step == 0)
                    {
                        // 불 앞 2.5m 로 리그 이동
                        var cam = UnityEngine.Camera.main;
                        if (fire && cam)
                        {
                            var want = fire.transform.position + new UnityEngine.Vector3(.8f, 0, -2.5f);
                            var d = want - cam.transform.position; d.y = 0;
                            cam.transform.root.position += d;
                        }
                        // 핀 안 뽑고 트리거 → 분사 안 돼야 함
                        mgrX.SelectEnter(h1, grab);
                        tool.forceTrigger = true;
                        sb.AppendLine($"grab selected={grab.isSelected} by {((UnityEngine.MonoBehaviour)h1).name} pos={tool.transform.position:F2}");
                        step = 1;
                    }
                    else if (step == 1 && t > 1)
                    {
                        sb.AppendLine($"trigger without pin: spraying={tool.Spraying} (expect False)");
                        if (tool.pinHandle) mgrX.SelectEnter(h2, tool.pinHandle);
                        sb.AppendLine($"pin pulled={tool.PinPulled} event={ScenarioEvents.HasRaised("extinguisher_pin")}");
                        if (fire) tool.aimOverride = fire.transform;
                        step = 2;
                    }
                    else if (step == 2 && t > 2)
                    {
                        sb.AppendLine($"spraying={tool.Spraying} remaining={tool.Remaining:F1} fire={(fire ? fire.intensity.ToString("F2") : "-")}");
                        step = 3;
                    }
                    else if (step == 3 && (t > 12 || (fire && fire.IsOut)))
                    {
                        sb.AppendLine($"after {t - 2:F1}s: fireOut={(fire ? fire.IsOut.ToString() : "-")} intensity={(fire ? fire.intensity.ToString("F2") : "-")} remaining={tool.Remaining:F1} fire_out_event={ScenarioEvents.HasRaised(ScenarioEvents.FireExtinguished)}");
                        tool.forceTrigger = false;
                        tool.aimOverride = null;
                        mgrX.SelectExit(h1, grab);
                        if (calls.Length > 0)
                        {
                            var c = calls.OrderBy(x => x.transform.position.z).First();
                            if (c.callButton) mgrX.SelectEnter(h1, c.callButton);
                            sb.AppendLine($"intercom at z={c.transform.position.z:F2} pressed state={c.State}");
                            step = 4; t0 = EditorApplication.timeSinceStartup;
                        }
                        else step = 9;
                    }
                    else if (step == 4 && t > 7)
                    {
                        var c = calls.OrderBy(x => x.transform.position.z).First();
                        sb.AppendLine($"intercom state={c.State} intercom_called={ScenarioEvents.HasRaised(ScenarioEvents.IntercomCalled)}");
                        if (c.callButton && c.callButton.isSelected) mgrX.SelectExit(h1, c.callButton);
                        sb.AppendLine($"dropped extinguisher y={tool.transform.position.y:F2} kinematic={tool.GetComponent<UnityEngine.Rigidbody>().isKinematic}");
                        step = 9;
                    }
                    if (step == 9) { EditorApplication.update -= run; File.WriteAllText(Dir + "test.txt", sb.ToString()); }
                }
                catch (Exception e) { sb.AppendLine("EXC " + e); EditorApplication.update -= run; File.WriteAllText(Dir + "test.txt", sb.ToString()); }
            };
            EditorApplication.update += run;
            return "started\n" + sb;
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
                    SessionState.SetBool("ScenarioBridge.restore", true);
                }
                else if (cmd == "next")
                {
                    ScenarioManager.Instance.NextScenario();
                    double until = EditorApplication.timeSinceStartup + 5;
                    var trace = new System.Text.StringBuilder();
                    EditorApplication.CallbackFunction rec = null;
                    rec = () =>
                    {
                        var c = UnityEngine.Camera.main;
                        trace.AppendLine($"{EditorApplication.timeSinceStartup:F2} {UnityEngine.Time.frameCount} {(c ? c.transform.position.ToString() + " " + c.gameObject.scene.name : "no cam")}");
                        if (EditorApplication.timeSinceStartup > until) { EditorApplication.update -= rec; File.WriteAllText(Dir + "trace.txt", trace.ToString()); }
                    };
                    EditorApplication.update += rec;
                    result = "next";
                }
                else if (cmd.StartsWith("move "))
                {
                    var v = cmd.Substring(5).Split(' ');
                    var o = UnityEngine.Camera.main.transform.root;
                    o.position = new UnityEngine.Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
                    result = "moved " + o.name;
                }
                else if (cmd.StartsWith("near "))
                {
                    // near x y z r : 이 점 근처를 지나는 렌더러
                    var a = cmd.Substring(5).Split(' ');
                    var pt = new UnityEngine.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]));
                    float r = float.Parse(a[3]);
                    var sb = new System.Text.StringBuilder();
                    UnityEngine.SceneManagement.Scene opened = default;
                    if (!UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenarioBuilder.EnvScene).isLoaded)
                        opened = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenarioBuilder.EnvScene, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                    try
                    {
                        foreach (var rd in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
                        {
                            if (rd.gameObject.scene.path != ScenarioBuilder.EnvScene) continue;
                            if (rd.bounds.SqrDistance(pt) > r * r) continue;
                            var mf = rd.GetComponent<UnityEngine.MeshFilter>();
                            sb.AppendLine($"{rd.name} <- {(rd.transform.parent ? rd.transform.parent.name : "-")} <- {(rd.transform.parent && rd.transform.parent.parent ? rd.transform.parent.parent.name : "-")} min={rd.bounds.min:F3} max={rd.bounds.max:F3} mesh={(mf && mf.sharedMesh ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : "-")} static={rd.gameObject.isStatic}");
                        }
                    }
                    finally { if (opened.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(opened, true); }
                    result = sb.ToString();
                }
                else if (cmd.StartsWith("probe "))
                {
                    var names = cmd.Substring(6).Split(',');
                    var sb = new System.Text.StringBuilder();
                    UnityEngine.SceneManagement.Scene opened = default;
                    if (!UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenarioBuilder.EnvScene).isLoaded)
                        opened = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenarioBuilder.EnvScene, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                    try
                    {
                        foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
                            foreach (var n in names)
                                if (t.name.StartsWith(n.Trim()))
                                {
                                    var rs = t.GetComponentsInChildren<UnityEngine.Renderer>(true);
                                    var b = rs.Length > 0 ? rs[0].bounds : new UnityEngine.Bounds(t.position, UnityEngine.Vector3.zero);
                                    foreach (var r in rs) b.Encapsulate(r.bounds);
                                    sb.AppendLine($"{t.name} parent={(t.parent ? t.parent.name : "-")} pos={t.position:F3} rot={t.eulerAngles:F0} min={b.min:F3} max={b.max:F3}");
                                }
                    }
                    finally { if (opened.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(opened, true); }
                    result = sb.ToString();
                }
                else if (cmd.StartsWith("shot "))
                {
                    // shot <scenario> <name> px py pz lx ly lz [fov]
                    var a = cmd.Substring(5).Split(' ');
                    float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
                    result = ScenarioPreview.ShootOne(a[0], a[1], new UnityEngine.Vector3(F(2), F(3), F(4)), new UnityEngine.Vector3(F(5), F(6), F(7)), a.Length > 8 ? F(8) : 70);
                }
                else if (cmd == "equiptest")
                {
                    result = EquipTest();
                }
                else if (cmd == "xrinfo")
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var m in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>(UnityEngine.FindObjectsSortMode.None))
                        sb.AppendLine($"MANAGER {m.name} id={m.GetInstanceID()} scene={m.gameObject.scene.name}");
                    foreach (var i in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor>(UnityEngine.FindObjectsSortMode.None))
                        sb.AppendLine($"interactor {i.name} scene={i.gameObject.scene.name} mgr={(i.interactionManager ? i.interactionManager.GetInstanceID().ToString() : "null")}");
                    foreach (var i in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>(UnityEngine.FindObjectsSortMode.None))
                        if (i.gameObject.scene.name.StartsWith("Scenario")) sb.AppendLine($"interactable {i.name} mgr={(i.interactionManager ? i.interactionManager.GetInstanceID().ToString() : "null")} layers={i.interactionLayers.value}");
                    result = sb.ToString();
                }
                else if (cmd == "state" || cmd.StartsWith("raise "))
                {
                    if (cmd.StartsWith("raise ")) ScenarioEvents.Raise(cmd.Substring(6).Trim());
                    var m = ScenarioManager.Instance ? ScenarioManager.Instance : UnityEngine.Object.FindAnyObjectByType<ScenarioManager>();
                    var d = m ? m.definition : null;
                    result = m ? $"state={m.state} branch={m.ChosenBranch ?? "-"} alt={m.AltSuccess} cur={m.CurrentObjective}:{(d && m.CurrentObjective < d.objectives.Length ? d.objectives[m.CurrentObjective].title : "-")}" : "no manager";
                }
                else if (cmd == "droptest")
                {
                    // 소화기를 객실 바닥 위 1m 에서 놓아 바닥에 멈추는지
                    var tool = UnityEngine.Object.FindObjectsByType<ExtinguisherTool>(UnityEngine.FindObjectsSortMode.None).OrderBy(t => t.transform.position.z).First();
                    var rb = tool.GetComponent<UnityEngine.Rigidbody>();
                    tool.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>().enabled = true;
                    typeof(ExtinguisherTool).GetField("taken", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(tool, true);
                    tool.transform.position = new UnityEngine.Vector3(13.3f, 1.0f, -7f);
                    rb.isKinematic = false;
                    bool hit = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(13.3f, .9f, -7f), UnityEngine.Vector3.down, out var h, 5);
                    double until = EditorApplication.timeSinceStartup + 3;
                    EditorApplication.CallbackFunction cb = null;
                    cb = () => { if (EditorApplication.timeSinceStartup < until) return; EditorApplication.update -= cb; File.WriteAllText(Dir + "test.txt", $"floor hit={hit} {(hit ? h.collider.name + " y=" + h.point.y.ToString("F3") : "")} tool y={tool.transform.position.y:F3}"); };
                    EditorApplication.update += cb;
                    result = "dropping";
                }
                else if (cmd == "campos")
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Camera>(UnityEngine.FindObjectsSortMode.None))
                        sb.AppendLine(c.name + " " + c.gameObject.scene.name + " " + c.transform.position + " root=" + c.transform.root.name + " " + c.transform.root.position);
                    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) sb.AppendLine("scene " + UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name);
                    result = sb.ToString();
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
