using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;
using static SubwayVR.Scenarios.EditorTools.ScenarioTunnelBuilder;

namespace SubwayVR.Scenarios.EditorTools
{
    /// <summary>
    /// Tools > SubwayVR > Scenarios > Build all
    /// 시나리오 재질·프리팹·설정·씬 3개를 만든다. 현재 열려 있는 씬은 건드리지 않는다.
    /// </summary>
    public static class ScenarioBuilder
    {
        const string R = ScenarioAssets.Root;
        const string EscapeScene = "Assets/Project_Subway/Scenes/Escape_Basic.unity";
        const string RevisionScene = "Assets/Project_Subway/Scenes/Subway_Environment_Revision.unity";
        /// <summary>VR 리그·탈출 흐름이 들어간 씬이 있으면 그것을, 없으면 환경 씬을 공통 베이스로 쓴다.</summary>
        public static string EnvScene => File.Exists(EscapeScene) ? EscapeScene : RevisionScene;
        static readonly StringBuilder log = new StringBuilder();
        const string WorkScene = R + "__ScenarioBuildWork.unity";

        [MenuItem("Tools/SubwayVR/Scenarios/Build all (prefabs + scenes)")]
        public static string BuildAll()
        {
            log.Clear();
            if (EditorApplication.isPlaying) return "플레이 중에는 실행할 수 없습니다";
            var active = SceneManager.GetActiveScene();
            string activePath = active.path;
            Scene work = default;
            var reopen = new System.Collections.Generic.List<string>();
            try
            {
                // 다시 만들 시나리오 씬이 에디터에 열려 있으면 저장이 실패하므로 잠시 닫았다가 끝나고 다시 연다
                var targets = new[] { "Scenario_01_Smoke", "Scenario_02_SmallFire", "Scenario_03_LargeFire_Tunnel" }.Select(n => R + "Scenes/" + n + ".unity").ToArray();
                foreach (var t in targets)
                {
                    var open = SceneManager.GetSceneByPath(t);
                    if (open.IsValid() && open.isDirty) return "저장 안 된 변경이 있는 시나리오 씬이 열려 있어 중단: " + t;
                }
                Log("프롭: " + SubwayVR.Props.EditorTools.PropsBuilder.BuildAll());
                ScenarioAssets.EnsureFolders();
                // 임시 작업 씬 (사용자가 열어 둔 씬을 더럽히지 않기 위해)
                work = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                // 제목 없는 씬이 둘 이상이면 새 씬을 못 만들므로 작업 씬은 임시 파일로 저장해 둔다
                EditorSceneManager.SaveScene(work, WorkScene);
                SceneManager.SetActiveScene(work);
                foreach (var t in targets)
                {
                    var open = SceneManager.GetSceneByPath(t);
                    if (!open.IsValid() || !open.isLoaded) continue;
                    reopen.Add(t);
                    EditorSceneManager.CloseScene(open, true);
                }

                ScenarioVfxBuilder.Materials();
                var fireSmall = ScenarioVfxBuilder.SavePrefab(ScenarioVfxBuilder.Fire("Fire_Small", 1, false), "Fire_Small");
                var fireLarge = ScenarioVfxBuilder.SavePrefab(ScenarioVfxBuilder.Fire("Fire_Large", 2.6f, true), "Fire_Large");
                var smokeSource = ScenarioVfxBuilder.SavePrefab(ScenarioVfxBuilder.SmokeSource("SmokeSource"), "SmokeSource");
                var gate = ScenarioVfxBuilder.SavePrefab(PlatformEndGate(), "PlatformEndGate");
                var detour = ScenarioVfxBuilder.SavePrefab(DetourBoard(), "DetourBoard");
                var tunnel = ScenarioVfxBuilder.SavePrefab(Tunnel(), "TunnelEscapeRoute");
                ScenarioTrainEquipment.BuildPrefabs();
                Log("프리팹 생성 완료");

                var d1 = DefSmoke();
                var d2 = DefSmallFire();
                var d3 = DefLargeFire();
                AssetDatabase.SaveAssets();


                // --- 씬 1: 연기 ---
                MakeScene("Scenario_01_Smoke", d1, ScenarioEvents.ReachedExit, root =>
                {
                    var h = Group(root, "Hazards");
                    Smoke(h, "Smoke_Train", new V(X0, 1.25f, Center + 3), new V(3.1f, 2.5f, 24), 0, 1);
                    Smoke(h, "Smoke_Platform", new V(17.9f, F + 1.8f, Center), new V(5.9f, 3.5f, 24), 6, .9f);
                    Smoke(h, "Smoke_Stair", new V(24.5f, F + 2.6f, Center), new V(7, 4.5f, 3.4f), 14, .6f);
                    Place(smokeSource, h, new V(X0, TB + .2f, Center - 13.5f));   // 열차 하부 발연 (객차 뒤쪽 선로)
                    Place(smokeSource, h, new V(X0 - 1.6f, TB + .2f, Center - 6.5f));
                    CommonZones(root);
                });

                // --- 씬 2: 작은 불 ---
                MakeScene("Scenario_02_SmallFire", d2, ScenarioEvents.ReachedExit, root =>
                {
                    var h = Group(root, "Hazards");
                    var fire = Place(fireSmall, h, new V(12.45f, .12f, 12.2f));
                    fire.GetComponent<FireHazard>().fireId = "car_fire";
                    fire.GetComponent<FireHazard>().uncontrollableAt = .85f;   // 약 1분 반 뒤 진화 불가 → 대피만 가능
                    var look = fire.AddComponent<ScenarioLookTarget>();
                    look.eventId = "fire_spotted";
                    // 불이 붙은 짐(가방) 표현
                    var bag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bag.name = "Burning bag";
                    Object.DestroyImmediate(bag.GetComponent<Collider>());
                    bag.transform.SetParent(fire.transform, false);
                    bag.transform.localPosition = new V(0, .12f, 0);
                    bag.transform.localScale = new V(.45f, .25f, .3f);
                    bag.GetComponent<MeshRenderer>().sharedMaterial = ScenarioAssets.Lit("M_Charred", new Color(.06f, .05f, .05f), 0, .1f);
                    Smoke(h, "Smoke_Car", new V(X0, 1.5f, Center + 6), new V(3.1f, 2.2f, 16), 4, .55f);
                    CommonZones(root);
                });

                // --- 씬 3: 큰불 + 터널 대피 ---
                MakeScene("Scenario_03_LargeFire_Tunnel", d3, ScenarioEvents.ReachedSafeZone, root =>
                {
                    var h = Group(root, "Hazards");
                    Place(fireLarge, h, new V(X0, .1f, -6.9f)).GetComponent<FireHazard>().fireId = "car_rear";
                    var stairFire = Place(fireLarge, h, new V(22.2f, F + .35f, Center));
                    stairFire.GetComponent<FireHazard>().fireId = "exit_stair";
                    Smoke(h, "Smoke_Train", new V(X0, 1.25f, Center + 3), new V(3.1f, 2.5f, 24), 0, 1);
                    Smoke(h, "Smoke_Platform", new V(17.9f, F + 1.8f, Center), new V(5.9f, 3.5f, 24), 3, 1);
                    Smoke(h, "Smoke_Stair", new V(24.5f, F + 2.6f, Center), new V(7, 4.5f, 3.4f), 0, 1);
                    Smoke(h, "Haze_TunnelNear", new V(X0 + .5f, F + .8f, 25), new V(6, 4.4f, 20), 10, .4f, true);
                    Smoke(h, "Haze_TunnelFar", new V(X0 + .5f, F + .8f, 46), new V(6, 4.4f, 22), 25, .22f, true);

                    var route = Group(root, "EscapeRoute");
                    Place(gate, route, V.zero);
                    Place(tunnel, route, V.zero);
                    Place(detour, route, new V(19.9f, F, 6.4f));
                    Place(detour, route, new V(19.9f, F, -2.0f));
                    CommonZones(root);
                    Zone(root, "Zone_Gate", "platform_end_gate", new V(15.8f, F + 1.2f, 13.6f), new V(1.8f, 2.6f, 1.8f));
                    Zone(root, "Zone_Track", ScenarioEvents.ReachedTrack, new V(15.8f, WY + 1.1f, 18.5f), new V(1.8f, 2.6f, 2));
                    Zone(root, "Zone_TunnelMid", "tunnel_follow_signs", new V(15.8f, WY + 1.1f, 28), new V(1.8f, 2.6f, 3));
                });

                AddToBuildSettings(EnvScene, R + "Scenes/Scenario_01_Smoke.unity", R + "Scenes/Scenario_02_SmallFire.unity", R + "Scenes/Scenario_03_LargeFire_Tunnel.unity");
                AssetDatabase.SaveAssets();
                Log("완료");
            }
            catch (Exception e)
            {
                Log("오류: " + e);
                Debug.LogException(e);
            }
            finally
            {
                foreach (var t in reopen)
                    if (File.Exists(t)) EditorSceneManager.OpenScene(t, OpenSceneMode.Additive);
                var back = string.IsNullOrEmpty(activePath) ? default : SceneManager.GetSceneByPath(activePath);
                if (back.IsValid() && back.isLoaded) SceneManager.SetActiveScene(back);
                if (work.IsValid() && work.isLoaded && SceneManager.sceneCount > 1)
                {
                    if (SceneManager.GetActiveScene() == work)
                        for (int i = 0; i < SceneManager.sceneCount; i++)
                            if (SceneManager.GetSceneAt(i) != work && SceneManager.GetSceneAt(i).isLoaded) { SceneManager.SetActiveScene(SceneManager.GetSceneAt(i)); break; }
                    EditorSceneManager.CloseScene(work, true);
                }
                if (File.Exists(WorkScene)) AssetDatabase.DeleteAsset(WorkScene);
            }
            File.WriteAllText("Temp/ScenarioBuild.txt", log.ToString());
            return log.ToString();
        }

        static void Log(string s) { log.AppendLine(s); Debug.Log("[SubwayVR] " + s); }

        static Transform Group(Transform p, string n) => ScenarioGeometry.Group(p, n);

        static GameObject Place(GameObject prefab, Transform parent, V pos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            return go;
        }

        static void Smoke(Transform p, string name, V center, V size, float delay, float strength, bool haze = false)
        {
            var go = ScenarioVfxBuilder.SmokeLayer(name, size, strength, haze);
            go.transform.SetParent(p, false);
            go.transform.position = center;
            var v = go.GetComponent<SmokeVolume>();
            v.startDelay = delay;
            v.strength = strength;
        }

        static void Zone(Transform p, string name, string id, V center, V size, string requires = null)
        {
            var z = new GameObject(name).AddComponent<ScenarioZone>();
            z.transform.SetParent(p, false);
            z.transform.position = center;
            z.size = size;
            z.eventId = id;
            z.requires = requires;
        }

        /// <summary>모든 시나리오 공통: 승강장 도착, 출구 계단 위 도착.</summary>
        static void CommonZones(Transform root)
        {
            var g = Group(root, "Zones");
            Zone(g, "Zone_Platform", ScenarioEvents.ReachedPlatform, new V(18.1f, F + 1.2f, Center), new V(5.2f, 2.6f, 23));
            Zone(g, "Zone_ExitTop", ScenarioEvents.ReachedExit, new V(28.0f, F + 2.916f + 1.1f, Center), new V(2.6f, 2.6f, 3.3f));
        }

        static void MakeScene(string name, ScenarioDefinition def, string successEvent, Action<Transform> fill)
        {
            string path = R + "Scenes/" + name + ".unity";
            var prevActive = SceneManager.GetActiveScene();
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(s);
            try
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = def.ambientColor;
                RenderSettings.fog = true;
                RenderSettings.fogColor = def.fogColor;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogDensity = def.baseFogDensity;

                var root = new GameObject("Scenario | " + def.displayName).transform;
                var mgrGo = new GameObject("ScenarioManager");
                mgrGo.transform.SetParent(root, false);
                var mgr = mgrGo.AddComponent<ScenarioManager>();
                mgr.definition = def;
                mgr.environmentScene = EnvScene;
                mgr.successEvent = successEvent;
                mgrGo.AddComponent<ScenarioAudio>();
                fill(root);
                ScenarioTrainEquipment.Place(root);
                var props = AssetDatabase.LoadAssetAtPath<GameObject>(SubwayVR.Props.EditorTools.PropsBuilder.LayoutPrefab);
                if (props) PrefabUtility.InstantiatePrefab(props, root);
                if (!EditorSceneManager.SaveScene(s, path)) throw new Exception("씬 저장 실패 " + path);
                Log("씬 저장: " + path);
            }
            finally
            {
                if (prevActive.IsValid()) SceneManager.SetActiveScene(prevActive);
                EditorSceneManager.CloseScene(s, true);
            }
        }

        static void AddToBuildSettings(params string[] paths)
        {
            var list = EditorBuildSettings.scenes.ToList();
            foreach (var p in paths)
                if (File.Exists(p) && !list.Any(x => x.path == p))
                    list.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static ScenarioDefinition Def(string file)
        {
            string path = R + "Definitions/" + file + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>(path);
            if (!d)
            {
                d = ScriptableObject.CreateInstance<ScenarioDefinition>();
                AssetDatabase.CreateAsset(d, path);
            }
            return d;
        }

        static ScenarioObjective O(string id, string title, string hint, bool optional = false) => new ScenarioObjective { eventId = id, title = title, hint = hint, optional = optional };
        static ScenarioObjective B(string branch, string id, string title, string hint) => new ScenarioObjective { eventId = id, title = title, hint = hint, branch = branch };

        static ScenarioDefinition DefSmoke()
        {
            var d = Def("Scenario_01_Smoke");
            d.scenarioId = "smoke";
            d.displayName = "상황 1 · 연기로 시야가 차단된 열차";
            d.briefing = "열차 하부에서 발생한 연기가 객실과 승강장으로 퍼지고 있습니다.\n불길은 보이지 않지만 연기 때문에 앞이 잘 보이지 않습니다.\n\n자세를 낮추고 코와 입을 막은 채, 객차 끝 비상인터폰으로 기관사에게 알린 뒤\n비상개폐장치로 문을 열고 유도등을 따라 출구 계단 위까지 대피하세요.";
            d.timeLimit = 0;
            d.fogColor = new Color(.27f, .26f, .25f);
            d.baseFogDensity = .015f;
            d.standingFogDensity = .42f;
            d.crouchedFogDensity = .09f;
            d.crouchHeight = 1.15f;
            d.smokeBuildUpTime = 30;
            d.exposurePerSecond = 3.5f;
            d.crouchExposureFactor = .2f;
            d.failOnFullExposure = true;
            d.normalLightScale = .75f;
            d.powerFailure = false;
            d.flickerLights = true;
            d.emergencyLightScale = .3f;
            d.ambientColor = new Color(.5f, .52f, .55f);
            d.alarm = true;
            d.announcements = new[]
            {
                "승객 여러분, 열차 하부에서 연기가 발생하였습니다. 침착하게 기다려 주십시오.",
                "연기가 객실로 유입되고 있습니다. 자세를 낮추고 손수건이나 옷으로 코와 입을 막아 주십시오.",
                "출입문 옆 비상개폐장치를 이용해 문을 열고, 승강장 유도등을 따라 대피해 주십시오.",
            };
            d.announcementInterval = 10;
            d.hideInEnvironment = ScenarioTrainEquipment.HideRules;
            d.objectives = new[]
            {
                O(ScenarioEvents.Crouched, "자세를 낮추세요", "연기는 위로 올라갑니다. 몸을 숙이면 시야가 넓어지고 연기를 덜 마십니다."),
                O(ScenarioEvents.IntercomCalled, "비상인터폰으로 신고", "객차 양 끝 벽의 비상인터폰 호출 버튼을 눌러 기관사에게 연기 발생을 알리세요. (PC 테스트: 가까이서 T)"),
                O(ScenarioEvents.CockOperated, "비상개폐장치 조작", "출입문 옆 좌석 하부 콕크 또는 문 옆 상부 비상핸들의 덮개를 열고 손잡이를 돌리세요."),
                O(ScenarioEvents.TrainDoorOpen, "열차 문과 스크린도어 열기", "문을 손으로 밀어 여세요."),
                O(ScenarioEvents.ReachedPlatform, "승강장으로 나가기", "자세를 낮춘 채 벽이나 난간을 짚으며 이동하세요."),
                O(ScenarioEvents.LampTaken, "휴대용 비상조명등 꺼내기", "승강장 벽의 비상조명등함에서 조명등을 꺼내 켜세요.", true),
                O(ScenarioEvents.ReachedExit, "출구 계단 위로 대피", "초록색 출구 표지를 따라 계단을 올라가세요."),
            };
            d.successDebrief = "연기 상황에서는 자세를 낮추고 코·입을 막은 채, 벽을 짚으며 유도등 방향으로 이동하는 것이 가장 중요합니다.";
            d.failDebrief = "연기를 마시면 수 분 안에 의식을 잃을 수 있습니다. 서 있는 시간을 줄이고 자세를 낮춰 이동하세요.";
            EditorUtility.SetDirty(d);
            return d;
        }

        static ScenarioDefinition DefSmallFire()
        {
            var d = Def("Scenario_02_SmallFire");
            d.scenarioId = "small_fire";
            d.displayName = "상황 2 · 객실 안 작은 화재";
            d.briefing = "객차 끝 좌석 쪽에서 짐에 불이 붙었습니다. 아직 불길이 작습니다.\n\n화재 위치를 확인하고 판단하세요.\n· 불이 작으면: 객차 끝 소화기로 초기 진화\n· 불이 커졌거나 자신이 없으면: 바로 대피\n불은 점점 커지며, 천장까지 번지면 소화기로는 끌 수 없습니다.";
            d.timeLimit = 0;
            d.fogColor = new Color(.3f, .29f, .28f);
            d.baseFogDensity = .008f;
            d.standingFogDensity = .2f;
            d.crouchedFogDensity = .05f;
            d.crouchHeight = 1.15f;
            d.smokeBuildUpTime = 60;
            d.exposurePerSecond = 2;
            d.crouchExposureFactor = .3f;
            d.failOnFullExposure = true;
            d.normalLightScale = 1;
            d.powerFailure = false;
            d.flickerLights = false;
            d.emergencyLightScale = .3f;
            d.ambientColor = new Color(.62f, .65f, .69f);
            d.alarm = false;
            d.announcements = new[]
            {
                "승객 여러분, 객실 내 화재가 감지되었습니다. 객실 양 끝 소화기 위치를 확인해 주십시오.",
                "불이 작으면 소화기로 초기 진화하시고, 불이 커지면 무리하지 말고 대피해 주십시오.",
                "열차가 곧 정차합니다. 출입문이 열리면 승강장으로 대피해 주십시오.",
            };
            d.announcementInterval = 11;
            d.hideInEnvironment = ScenarioTrainEquipment.HideRules;
            d.objectives = new[]
            {
                O("fire_spotted", "화재 위치 확인", "연기가 나는 객차 끝 좌석 쪽을 바라보세요."),
                // 갈래 A: 초기 진화
                B("extinguish", "extinguisher_taken", "소화기로 초기 진화", "불이 아직 작다면 가까운 객차 끝 소화기를 손으로 잡아 꺼내세요. (PC: G)"),
                B("extinguish", "extinguisher_pin", "안전핀 뽑기", "다른 손으로 손잡이 위 노란 고리를 잡아 당기세요. (PC: P)"),
                B("extinguish", ScenarioEvents.FireExtinguished, "불의 아래쪽에 분사", "2~3m 떨어져 노즐을 불 밑동으로 향하고 트리거(레버)를 꽉 쥐세요. 불이 천장까지 커지면 즉시 대피! (PC: 왼클릭)"),
                // 갈래 B: 대피
                B("evacuate", ScenarioEvents.CockOperated, "즉시 대피", "불이 커졌거나 자신이 없으면 출입문 옆 비상개폐장치로 문을 열고 불에서 멀어지세요."),
                B("evacuate", ScenarioEvents.TrainDoorOpen, "열차 문과 스크린도어 열기", "문을 손으로 밀어 여세요."),
                B("evacuate", ScenarioEvents.ReachedPlatform, "승강장으로 나가기", "불에서 멀어지는 방향으로 이동하세요."),
                B("evacuate", ScenarioEvents.ReachedExit, "출구 계단 위로 대피", "초록색 출구 표지를 따라 계단을 올라가세요."),
            };
            d.successDebrief = "불이 크거나 진화에 자신이 없을 때 바로 대피한 것은 올바른 판단입니다. 작은 불이라면 소화기로 초기 진화할 수도 있지만, 불이 천장에 닿을 정도로 커지면 즉시 대피해야 합니다.";
            d.altSuccessEvent = ScenarioEvents.FireExtinguished;
            d.altSuccessTitle = "초기 진화 성공";
            d.altSuccessDebrief = "작은 불을 소화기로 초기에 진화했습니다. 핀 뽑기 → 노즐 조준(불의 아래쪽) → 레버 쥐기 순서를 기억하세요. 진화 후에도 연기가 남아 있으면 비상인터폰으로 알리고 승무원 안내에 따르세요.";
            d.failDebrief = "불에 너무 가까이 가거나 연기 속에 오래 머물렀습니다. 진화가 어렵다면 바로 대피하세요.";
            EditorUtility.SetDirty(d);
            return d;
        }

        static ScenarioDefinition DefLargeFire()
        {
            var d = Def("Scenario_03_LargeFire_Tunnel");
            d.scenarioId = "large_fire_tunnel";
            d.displayName = "상황 3 · 큰불 — 터널을 통한 대피";
            d.briefing = "객차 뒤쪽에서 큰불이 났고, 승강장 출구 계단 아래에도 불이 번졌습니다.\n곧 정전이 되어 비상조명만 남습니다.\n\n열차에서 승강장으로 나온 뒤, 출구 계단 대신 승강장 끝 비상문으로 가서\n선로 옆 대피로와 유도등을 따라 터널 속 안전구역까지 이동하세요.";
            d.timeLimit = 480;
            d.fogColor = new Color(.18f, .17f, .16f);
            d.baseFogDensity = .03f;
            d.standingFogDensity = .5f;
            d.crouchedFogDensity = .12f;
            d.crouchHeight = 1.15f;
            d.smokeBuildUpTime = 20;
            d.exposurePerSecond = 3;
            d.crouchExposureFactor = .22f;
            d.failOnFullExposure = true;
            d.normalLightScale = .9f;
            d.powerFailure = true;
            d.powerFailureAt = 10;
            d.flickerLights = false;
            d.emergencyLightScale = .12f;
            d.ambientColor = new Color(.42f, .44f, .47f);
            d.alarm = true;
            d.announcements = new[]
            {
                "화재가 발생하였습니다. 승객 여러분은 침착하게 대피해 주십시오.",
                "출구 계단 쪽에 화재가 발생하였습니다. 출구 계단으로 대피하지 마십시오.",
                "승강장 끝 비상문을 통해 선로 옆 대피로로 이동해 주십시오. 선로 위 전차선에 손대지 마십시오.",
                "터널 벽의 초록색 유도등과 거리 표지를 따라 가장 가까운 비상구로 이동해 주십시오.",
            };
            d.announcementInterval = 10;
            d.hideInEnvironment = new[] { "End wall|10|20", "End band|10|20", "Route band|10|20", "Tunnel end|30|40" }.Concat(ScenarioTrainEquipment.HideRules).ToArray();
            d.objectives = new[]
            {
                O(ScenarioEvents.CockOperated, "비상개폐장치 조작", "출입문 옆 콕크 또는 비상핸들로 문을 여세요. 불이 난 뒤쪽 객차에서 멀어지세요."),
                O(ScenarioEvents.TrainDoorOpen, "열차 문과 스크린도어 열기", "문을 손으로 밀어 여세요."),
                O(ScenarioEvents.ReachedPlatform, "승강장으로 나가기", "출구 계단 쪽은 불길이 있습니다. 빨간 안내판을 확인하세요."),
                O("platform_end_gate", "승강장 끝 비상문으로 이동", "승강장 끝(열차 앞쪽) 초록색 '비상구' 표지가 있는 문으로 가세요."),
                O(ScenarioEvents.ReachedTrack, "계단으로 선로 옆 대피로에 내려가기", "난간을 잡고 천천히 내려가세요."),
                O("tunnel_follow_signs", "유도등을 따라 터널 이동", "벽의 거리 표지가 가리키는 방향으로 대피로를 따라 걸으세요."),
                O(ScenarioEvents.ReachedSafeZone, "비상구를 지나 안전구역 도착", "초록색 '비상구' 표지가 있는 연결통로로 들어가세요."),
            };
            d.successDebrief = "역 출구가 막히면 승강장 끝 비상문 → 선로 옆 대피로 → 유도등 방향의 비상구(연결통로)를 이용해 안전구역으로 대피합니다.";
            d.failDebrief = "큰불에서는 연기와 열이 매우 빠르게 퍼집니다. 불의 반대 방향, 유도등 방향으로 자세를 낮춰 신속히 이동하세요.";
            EditorUtility.SetDirty(d);
            return d;
        }
    }
}
