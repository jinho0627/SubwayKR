// 교육용 씬 빌더 (2/2): 최신 맵(Escape_Basic)을 복사하고 Scenarios 씬의 소품·효과를 옮겨 와 3개 교육 씬을 만든다.
//  - 메뉴: Tools/SubwayEdu/3개 씬 모두 다시 만들기  (같은 경로의 씬을 덮어쓴다. 원본 맵·프리팹은 바꾸지 않는다)
//  - 결과: Assets/Project_Subway/Education/Scenes/{Practice, Chapter01_Blackout, Chapter02_Fire}.unity
// 기존 게임 코드(시나리오 매니저·점수·타이머·독성·HP·화재 로직·HUD·기존 상호작용 스크립트)는 붙이지 않는다.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace SubwayEdu.EditorTools
{
    public static class EduSceneBuilder
    {
        const string Source = "Assets/Project_Subway/Scenes/Escape_Basic.unity";          // 최신 맵 (main)
        const string ScenarioProps = "Assets/Project_Subway/Scenarios/Scenes/Scenario_02_SmallFire.unity"; // 역사 비상설비·-Z 끝 장비
        const string ScenarioSmoke = "Assets/Project_Subway/Scenarios/Scenes/Scenario_01_Smoke.unity";     // 연기 효과
        public const string SceneDir = EduMeshKit.Root + "Scenes/";
        const string CabinetPrefab = "Assets/Project_Subway/Props/Prefabs/EmergencySuppliesCabinet.prefab";
        const string FirePrefab = "Assets/Project_Subway/Scenarios/Prefabs/Fire_Small.prefab";
        const float DoorZ = 2.543f;                 // 지정 출입문 (2번 문, 계단 정면)
        static readonly float[] Stops = { -4.727f, 2.543f, 9.8376f };

        enum Kind { Practice, Blackout, Fire }
        static readonly StringBuilder log = new StringBuilder();
        static void Log(string s) => log.AppendLine(s);

        [MenuItem("Tools/SubwayEdu/3개 씬 모두 다시 만들기")]
        static void Menu() => Debug.Log(BuildAll());

        public static string BuildAll()
        {
            log.Clear();
            Log(EduMaskBuilder.Build());
            Build(Kind.Practice, "Practice");
            Build(Kind.Blackout, "Chapter01_Blackout");
            Build(Kind.Fire, "Chapter02_Fire");
            SetBuildScenes();
            EditorSceneManager.OpenScene(SceneDir + "Practice.unity");
            System.IO.File.WriteAllText("Temp/ClaudeBridge/build.txt", log.ToString());
            return log.ToString();
        }

        // ------------------------------------------------------------------
        static Scene scene;
        static Transform edu;
        static IEnumerable<Transform> All() => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true));
        static Transform Find(string name, System.Func<Transform, bool> pred = null) => All().FirstOrDefault(t => t.name == name && (pred == null || pred(t)));
        static T Need<T>(T v, string what) where T : Object { if (!v) throw new System.Exception("찾을 수 없음: " + what); return v; }
        static void ClearStatic(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); }

        static void Build(Kind kind, string name)
        {
            string path = SceneDir + name + ".unity";
            System.IO.Directory.CreateDirectory(SceneDir);
            if (System.IO.File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CopyAsset(Source, path);
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Log($"== {name}");

            var oldCam = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Main Camera");
            if (oldCam) oldCam.SetActive(false);
            PrepareBase();

            edu = new GameObject("EDU (교육용 - 새 진행·상호작용)").transform;
            new GameObject("XR Interaction Manager", typeof(XRInteractionManager)).transform.SetParent(edu);

            Vector3 start; float yaw;
            switch (kind)
            {
                case Kind.Practice: start = new Vector3(13.85f, .02f, DoorZ); yaw = 90; break;
                case Kind.Blackout: start = new Vector3(13.25f, .02f, 9.0f); yaw = 0; break;
                default: start = new Vector3(13.6f, .02f, 3.6f); yaw = 0; break;
            }
            var rig = EduRigHud.BuildRig(edu, start, yaw, kind == Kind.Practice);
            var hud = EduRigHud.BuildHud(edu, rig.cam);

            var trainDoor = BuildTrainDoor();
            var screenDoor = BuildScreenDoor();
            BuildBlockers();
            var lower = BuildSeatCock(trainDoor);
            var upper = BuildDial(trainDoor);
            var intercom = BuildIntercom(kind);
            var ext = BuildExtinguisher();
            var (lampPanel, lamps) = BuildLampCabinet();
            ImportScenarioProps(kind); // 시나리오 씬의 비상용품함(마스크 보관함)을 이 단계에서 가져와 그대로 사용
            var (mask, cabDoor) = BuildReliefCabinet(rig.vision);
            StationDressing(); // 소품 정리·역 이름·바닥 유도등·비상용품함 비상등·유도등 상시 점등 (모든 씬)

            var platformZone = Zone("Zone_Platform", new Vector3(18f, 1.2f, 2.5f), new Vector3(5.2f, 2.6f, 23.8f), "");
            var exitZone = Zone("Zone_ExitTop", new Vector3(28.2f, 3.9f, 2.54f), new Vector3(2.6f, 2.2f, 3.4f), "");

            switch (kind)
            {
                case Kind.Practice:
                {
                    var hydrant = Zone("Zone_Hydrant", new Vector3(20.0f, 1.2f, 5.9f), new Vector3(1.6f, 2.4f, 1.6f),
                        "옥내소화전 위치입니다. 이 체험에서는 위치만 확인합니다. (소화전 조작은 다루지 않음)");
                    var stair = Zone("Zone_StairBottom", new Vector3(21.9f, 1.6f, 2.54f), new Vector3(2.0f, 3.0f, 3.4f),
                        "출구 계단입니다. 정전·화재 때 유도등을 따라 이 계단으로 대피합니다.");
                    var target = BuildSprayTarget();
                    var anchors = new List<TeleportationAnchor>
                    {
                        Anchor("Anchor_TrainDoor", new Vector3(14.0f, .02f, DoorZ), 90),
                        Anchor("Anchor_CarEnd", new Vector3(13.35f, .02f, 14.6f), 0),
                    };
                    var platformAnchors = new[]
                    {
                        Anchor("Anchor_Platform_Door", new Vector3(16.3f, .01f, DoorZ), 90),
                        Anchor("Anchor_Platform_Lamp", new Vector3(19.5f, .01f, 4.6f), 90),
                        Anchor("Anchor_Platform_Cabinet", new Vector3(19.55f, .01f, CabinetZ - .15f), 90),
                    };
                    foreach (var a in platformAnchors) a.gameObject.SetActive(false);
                    var flow = new GameObject("PracticeFlow").AddComponent<PracticeFlow>();
                    flow.transform.SetParent(edu);
                    flow.teleport = rig.teleport; flow.lowerCock = lower; flow.upperHandle = upper; flow.intercom = intercom;
                    flow.extinguisher = ext; flow.sprayTarget = target; flow.trainDoor = trainDoor; flow.screenDoor = screenDoor;
                    flow.mask = mask; flow.lampCabinetPanel = lampPanel; flow.flashlights = lamps;
                    flow.hydrantZone = hydrant; flow.stairZone = stair; flow.platformAnchors = platformAnchors;
                    flow.startButton = EduRigHud.MakeButton(hud.checklistPanel, "훈련 시작 → 챕터 1 (정전)", new Vector2(0, -238), new Vector2(360, 64), hud.loader.LoadChapter1);
                    ResultButtons(hud, ("연습 다시 하기", hud.loader.Restart));
                    break;
                }
                case Kind.Blackout:
                {
                    Blackout(false);
                    lower.allowed = false; upper.allowed = false;
                    var flow = new GameObject("BlackoutFlow").AddComponent<BlackoutFlow>();
                    flow.transform.SetParent(edu);
                    flow.intercom = intercom; flow.devices = new[] { lower, upper };
                    flow.trainDoor = trainDoor; flow.screenDoor = screenDoor; flow.platformZone = platformZone;
                    flow.lampCabinetPanel = lampPanel; flow.exitZone = exitZone;
                    ResultButtons(hud, ("챕터 2 시작 (화재)", hud.loader.LoadChapter2), ("다시 하기", hud.loader.Restart), ("연습으로", hud.loader.LoadPractice));
                    break;
                }
                case Kind.Fire:
                {
                    Blackout(true);
                    foreach (var d in new[] { lower, upper }) { d.allowed = false; d.notAllowedMessage = "이번 장에서는 출입문이 이미 열려 있습니다."; }
                    var (fire, marker) = BuildFire();
                    var alarm = new GameObject("StationAlarm").AddComponent<AudioSource>();
                    alarm.transform.SetParent(edu); alarm.transform.position = new Vector3(18f, 2.8f, 4f);
                    alarm.playOnAwake = false; alarm.spatialBlend = .4f; alarm.volume = .5f;
                    var flow = new GameObject("FireFlow").AddComponent<FireFlow>();
                    flow.transform.SetParent(edu);
                    flow.extinguisher = ext; flow.mask = mask; flow.fire = fire; flow.trainDoor = trainDoor; flow.screenDoor = screenDoor;
                    flow.platformZone = platformZone; flow.exitZone = exitZone; flow.alarm = alarm; flow.sprayPositionMarker = marker;
                    ResultButtons(hud, ("화재 챕터 다시 하기", hud.loader.Restart), ("연습으로 돌아가기", hud.loader.LoadPractice));
                    break;
                }
            }

            if (kind != Kind.Practice) ApplyBlackoutToImported();
            ReportOldScripts();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Log("saved " + path);
        }

        static void ResultButtons(EduRigHud.Hud hud, params (string label, UnityAction act)[] buttons)
        {
            float w = 260, gap = 20, total = buttons.Length * w + (buttons.Length - 1) * gap;
            for (int i = 0; i < buttons.Length; i++)
                EduRigHud.MakeButton(hud.resultPanel, buttons[i].label, new Vector2(-total / 2 + w / 2 + i * (w + gap), -235), new Vector2(w, 70), buttons[i].act);
        }

        // ---------------- 최신 맵(Escape_Basic) 정리 ----------------
        // 기존 탈출 게임(VR Escape: 흐름 관리자·구역·문 스크립트)과 기존 XR 리그를 제거한다.
        // 열차 문짝(이미 좌우로 나뉜 메시)만 남겨 새 장치가 사용한다. 원본 씬 파일은 바꾸지 않는다(복사본에서만 작업).
        static void PrepareBase()
        {
            var roots = scene.GetRootGameObjects();
            var vr = roots.FirstOrDefault(g => g.name == "VR Escape");
            if (vr)
            {
                var doors = vr.transform.Find("TrainDoors");
                if (doors)
                {
                    doors.SetParent(null);
                    doors.name = "TrainDoors (최신 맵 문짝)";
                    foreach (var gz in doors.GetComponentsInChildren<Transform>(true).Where(t => t.name == "GrabZone").ToArray()) Object.DestroyImmediate(gz.gameObject);
                }
                Object.DestroyImmediate(vr);
                Log("base: removed 'VR Escape' (old flow, zones, door scripts)");
            }
            foreach (var g in roots.Where(g => g && g.name.StartsWith("XR Origin"))) { Object.DestroyImmediate(g); Log("base: removed old XR Origin"); }
            int areas = 0;
            foreach (var a in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TeleportationArea>(true)).ToArray()) { Object.DestroyImmediate(a); areas++; }
            Log($"base: removed {areas} teleport areas (텔레포트는 연습 씬 표식으로만)");
            StripForeign(scene.GetRootGameObjects(), "base");
        }

        static T Ensure<T>(GameObject g) where T : Component { var x = g.GetComponent<T>(); return x ? x : g.AddComponent<T>(); }

        static bool Foreign(MonoBehaviour mb)
        {
            if (!mb) return true; // Missing Script
            var ns = mb.GetType().Namespace ?? "";
            return !(ns.StartsWith("SubwayEdu") || ns.StartsWith("UnityEngine") || ns.StartsWith("Unity.") || ns.StartsWith("TMPro"));
        }

        static void StripForeign(IEnumerable<GameObject> gos, string tag)
        {
            var names = new SortedDictionary<string, int>();
            foreach (var g in gos)
            {
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject) > 0) names["(Missing Script)"] = names.TryGetValue("(Missing Script)", out var m0) ? m0 + 1 : 1;
                foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>(true).Where(Foreign).ToArray())
                {
                    var n = mb.GetType().Name; names[n] = names.TryGetValue(n, out var k) ? k + 1 : 1;
                    Object.DestroyImmediate(mb);
                }
                // 기존 게임용 상호작용(잡기·버튼)도 시각 요소만 남기고 제거
                foreach (var x in g.GetComponentsInChildren<XRBaseInteractable>(true).Where(x => x.GetType().Namespace == null || !x.GetType().Namespace.StartsWith("SubwayEdu")).ToArray())
                {
                    if (x.GetComponent<EduInfo>()) continue;
                    var n = x.GetType().Name; names[n] = names.TryGetValue(n, out var k) ? k + 1 : 1;
                    Object.DestroyImmediate(x);
                }
            }
            if (names.Count > 0) Log($"{tag}: removed old scripts " + string.Join(", ", names.Select(p => $"{p.Key}×{p.Value}")));
        }

        static SlidingDoorPair BuildTrainDoorFromLeaves(Transform group, Transform basic)
        {
            var leaves = new EduConstrained[2];
            for (int side = 0; side < 2; side++)
            {
                var src = basic.Find(side == 0 ? "Leaf_Left" : "Leaf_Right");
                var leaf = new GameObject(side == 0 ? "Leaf_A (-Z)" : "Leaf_B (+Z)").transform;
                leaf.SetParent(group);
                leaf.position = new Vector3(14.74f, 0, DoorZ);
                foreach (var ch in src.Cast<Transform>().ToArray()) { ClearStatic(ch.gameObject); ch.SetParent(leaf, true); }
                var col = leaf.GetComponentsInChildren<BoxCollider>(true).FirstOrDefault(x => x.name == "polySurface1240") ?? BoxFromRenderers(leaf);
                var c = Constrained(leaf, EduConstrained.Mode.Slide, new Vector3(0, 0, side == 0 ? -1 : 1), 0, .66f, .66f, false, col);
                c.locked = true;
                Info(c, "열차 출입문", "잠금이 풀리면 {hand} Grip으로 문짝을 잡고 옆으로 밀기", "", .2f);
                leaves[side] = c;
            }
            Object.DestroyImmediate(basic.gameObject);
            var pair = group.gameObject.AddComponent<SlidingDoorPair>();
            pair.doorName = "열차 출입문"; pair.leafA = leaves[0]; pair.leafB = leaves[1]; pair.passWidth = .6f;
            pair.lockedMessage = "출입문이 잠겨 있습니다. 비상개방장치(하부 콕크 또는 상부 핸들)를 먼저 조작하세요.";
            Log("train door: used Escape_Basic split leaves");
            return pair;
        }

        // ---------------- Scenarios 씬의 소품·효과 재사용 ----------------
        // 역사 비상설비(화재경보 발신기·비상용품함·AED·SOS 전화·바닥 유도등·안내 포스터)와
        // 반대쪽(-Z) 객차 끝 인터폰·소화기 수납 벽을 옮겨 오고, 기존 시나리오 스크립트는 떼어낸다.
        public const float CabinetZ = -8.65f; // 끝 벽(z -9.41)에 붙임, 화재 안내 포스터(z -6.4)와 겹치지 않게
        static Transform imported;
        static readonly Dictionary<Transform, (Vector3 axis, float min, float max)> propSlides = new Dictionary<Transform, (Vector3, float, float)>();
        static readonly string[] HideRulesMinusZ =
        {
            "polySurface1392|-12|-10|11|15", "polySurface1383|-12|-10|11|15",
            "polySurface1292|-11|-5|11|12.6", "polySurface1314|-11|-10|11|12.6", "polySurface1313|-11|-10|11|12.6",
        };

        static void ImportScenarioProps(Kind kind)
        {
            imported = new GameObject("Scenarios 재사용 소품 (스크립트 제거됨)").transform;
            var picks = new List<GameObject>();
            var s = EditorSceneManager.OpenScene(ScenarioProps, OpenSceneMode.Additive);
            try
            {
                var root = s.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("Scenario"));
                var props = root ? root.transform.Find("StationEmergencyProps") : null;
                var equip = root ? root.transform.Find("Train emergency equipment (interactive)") : null;
                if (props) picks.Add(props.gameObject);
                if (equip) foreach (var n in new[] { "Intercom mount -Z", "Intercom -Z", "End wall recess -Z", "Extinguisher -Z (recess)" })
                    { var t = equip.Find(n); if (t) picks.Add(t.gameObject); }
                if (kind == Kind.Fire)
                {
                    var s1 = EditorSceneManager.OpenScene(ScenarioSmoke, OpenSceneMode.Additive);
                    var r1 = s1.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("Scenario"));
                    var smoke = r1 ? r1.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Smoke_Platform") : null;
                    var ceiling = smoke ? smoke.Find("CeilingSmoke") : null;
                    if (ceiling) picks.Add(ceiling.gameObject);
                    MoveIn(picks, s1);
                    EditorSceneManager.CloseScene(s1, true);
                    picks.Clear();
                }
                MoveIn(picks, s);
            }
            finally { EditorSceneManager.CloseScene(s, true); }
            SceneManager.SetActiveScene(scene);

            // -Z 끝: 수납 홈을 판 벽으로 바꿔 끼웠으므로 원본 벽·좌석 하부는 숨김
            int hidden = 0;
            foreach (var rule in HideRulesMinusZ)
                foreach (var t in All().Where(t => t && t.root != imported && Match(rule, t)).ToArray()) { t.gameObject.SetActive(false); hidden++; }
            // 원본 PropPart(시나리오에서 정한 문 이동 방향·거리)를 지우기 전에 기록
            propSlides.Clear();
            foreach (var mb in imported.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m && m.GetType().Name == "PropPart"))
            {
                var so = new SerializedObject(mb);
                if (so.FindProperty("kind").enumValueIndex != 2) continue; // Slide
                propSlides[mb.transform] = (so.FindProperty("axis").vector3Value, so.FindProperty("min").floatValue, so.FindProperty("max").floatValue);
            }
            // 가져온 -Z 소화기는 장식 (손잡이·핀 상호작용 없음, 제자리 고정)
            StripForeign(new[] { imported.gameObject }, "scenario props");
            foreach (var rb in imported.GetComponentsInChildren<Rigidbody>(true).ToArray()) Object.DestroyImmediate(rb);
            // 화재 장에서 가져온 연기는 천장 쪽 옅은 연기만 (농도 낮춤)
            foreach (var ps in imported.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main; main.playOnAwake = true;
                if (ps.name == "CeilingSmoke") { var em = ps.emission; em.rateOverTimeMultiplier *= .45f; ps.transform.position = new Vector3(18.6f, ps.transform.position.y, 8.2f); }
            }
            Log($"scenario props: imported {imported.childCount} groups, hid {hidden} original -Z parts");
        }

        static void MoveIn(List<GameObject> picks, Scene from)
        {
            foreach (var g in picks)
            {
                var outer = PrefabUtility.GetOutermostPrefabInstanceRoot(g);
                if (outer) PrefabUtility.UnpackPrefabInstance(outer, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (PrefabUtility.IsPartOfPrefabInstance(g)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(g), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                g.transform.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(g, scene);
                g.transform.SetParent(imported, true);
            }
        }

        static bool Match(string rule, Transform t)
        {
            var p = rule.Split('|');
            if (t.name != p[0]) return false;
            float F(int i, float d) => p.Length > i ? float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture) : d;
            var r = t.GetComponent<Renderer>(); var c = r ? r.bounds.center : t.position;
            return c.z >= F(1, float.NegativeInfinity) && c.z <= F(2, float.PositiveInfinity) && c.x >= F(3, float.NegativeInfinity) && c.x <= F(4, float.PositiveInfinity);
        }

        // 정전·화재 장: 가져온 소품의 조명은 끄고, 바닥 유도등(비상전원)만 밝게 남긴다
        static void ApplyBlackoutToImported()
        {
            foreach (var l in imported.GetComponentsInChildren<Light>(true)) if (l.name != "CabLampLight" && !l.name.StartsWith("IndicatorGlow")) l.enabled = false; // 비상등·표시등은 비상전원
            // 바닥 유도등은 StationDressing에서 항상 켜진 사진 모양으로 바꿈
        }
        // ---------------- 공통 부품 ----------------
        static EduInfo Info(Component c, string name, string howTo, string held = "", float reach = 0)
        {
            var i = c.gameObject.GetComponent<EduInfo>(); if (!i) i = c.gameObject.AddComponent<EduInfo>();
            i.displayName = name; i.howTo = howTo; i.heldHint = held; i.reach = reach;
            return i;
        }

        // 하부 콕크 모양: 회색 배관 가운데 주황빨강 볼밸브 몸체, 위 너트에서 옆으로 뻗은 납작한 긴 레버 (사용자 사진)
        static void ReshapeBallValve(Transform cock, Transform leverT)
        {
            var red = EduMeshKit.Lit("Edu_BallValve_Red", new Color(.62f, .2f, .1f), .35f, .2f);
            var handle = leverT.Find("CockHandle");
            foreach (var n in new[] { "Hub", "Offset", "Red grip" }) { var x = handle.Find(n); if (x) x.gameObject.SetActive(false); }
            foreach (var n in new[] { "ValveBody", "Neck", "Spindle", "Coupling", "Ferrule" })
                foreach (Transform x in cock) if (x.name == n) x.gameObject.SetActive(false);
            var endNut = leverT.Find("End nut"); if (endNut) endNut.gameObject.SetActive(false);
            // 몸체: 배관 중심(레버 축 아래 .048 m)에 볼 몸체와 양쪽 육각 너트
            var bodyRoot = new GameObject("BallValveBody").transform; bodyRoot.SetParent(cock, false);
            bodyRoot.position = leverT.position + new Vector3(0, -.048f, 0); bodyRoot.rotation = cock.rotation;
            EduMeshKit.Part(bodyRoot, "Ball", EduMeshKit.Save(EduMeshKit.Box(Vector3.zero, new Vector3(.07f, .062f, .058f)), "Edu_BallValve_Ball"), red);
            EduMeshKit.Part(bodyRoot, "NutL", EduMeshKit.Save(EduMeshKit.Box(new Vector3(-.047f, 0, 0), new Vector3(.024f, .05f, .05f)), "Edu_BallValve_NutL"), red);
            EduMeshKit.Part(bodyRoot, "NutR", EduMeshKit.Save(EduMeshKit.Box(new Vector3(.047f, 0, 0), new Vector3(.024f, .05f, .05f)), "Edu_BallValve_NutR"), red);
            EduMeshKit.Part(bodyRoot, "Stem", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, .038f, 0), new Vector3(.022f, .02f, .022f)), "Edu_BallValve_Stem"), red);
            // 레버: 축 위 사각 너트 + 왼쪽(-X)으로 뻗은 납작한 막대 (축과 함께 돈다)
            EduMeshKit.Part(handle, "LeverNut", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, -.002f, 0), new Vector3(.03f, .016f, .03f)), "Edu_BallValve_LeverNut"), red);
            EduMeshKit.Part(handle, "LeverBar", EduMeshKit.Save(EduMeshKit.Box(new Vector3(-.09f, .004f, 0), new Vector3(.17f, .006f, .022f)), "Edu_BallValve_LeverBar"), red);
            var grip = handle.Find("GripAnchor"); if (grip) grip.localPosition = new Vector3(-.13f, .004f, 0);
            foreach (var col in handle.GetComponents<Collider>()) Object.DestroyImmediate(col);
            var bc = handle.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(-.08f, .004f, 0); bc.size = new Vector3(.2f, .04f, .05f);
        }

        static EduConstrained Constrained(Transform t, EduConstrained.Mode mode, Vector3 axis, float min, float max, float complete, bool lockDone, params Collider[] cols)
        {
            ClearStatic(t.gameObject);
            var c = t.gameObject.AddComponent<EduConstrained>();
            c.mode = mode; c.localAxis = axis; c.min = min; c.max = max; c.completeAt = complete; c.lockWhenComplete = lockDone;
            c.colliders.Clear();
            foreach (var col in cols) if (col) c.colliders.Add(col);
            c.selectMode = InteractableSelectMode.Single;


            return c;
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static BoxCollider BoxFromRenderers(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = t.InverseTransformPoint(b.center);
            var s = t.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Max(.02f, Mathf.Abs(s.z)));
            return box;
        }

        static EduZone Zone(string name, Vector3 center, Vector3 size, string msg)
        {
            var g = new GameObject(name, typeof(BoxCollider));
            g.transform.SetParent(edu); g.transform.position = center;
            var b = g.GetComponent<BoxCollider>(); b.size = size; b.isTrigger = true;
            var z = g.AddComponent<EduZone>(); z.zoneName = name; z.enterMessage = msg;
            return z;
        }

        static TeleportationAnchor Anchor(string name, Vector3 pos, float yaw)
        {
            var g = new GameObject(name);
            g.transform.SetParent(edu);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var disk = EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, 0, 0), new Vector3(0, .02f, 0), .32f, 28), "TeleportMarker_Disk");
            var arrow = EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, .022f, .16f), new Vector3(.08f, .004f, .22f)), "TeleportMarker_Arrow");
            var glow = EduMeshKit.Lit("TeleportMarker_Glow", new Color(.2f, .85f, 1f), .3f, 0, new Color(.2f, .9f, 1.2f) * 1.6f);
            var white = EduMeshKit.Lit("TeleportMarker_Arrow", Color.white, .3f, 0, Color.white);
            EduMeshKit.Part(g.transform, "Disk", disk, glow);
            EduMeshKit.Part(g.transform, "Arrow", arrow, white);
            var box = g.AddComponent<BoxCollider>(); box.center = new Vector3(0, .03f, 0); box.size = new Vector3(.7f, .06f, .7f);
            var a = g.AddComponent<TeleportationAnchor>();
            a.colliders.Clear(); a.colliders.Add(box);
            a.teleportAnchorTransform = g.transform;
            a.matchOrientation = MatchOrientation.TargetUpAndForward;
            a.interactionLayers = InteractionLayerMask.GetMask("Teleport");
            return a;
        }

        // ---------------- 열차 출입문 (지정 문만 손으로 여는 좌우 문짝으로 분리) ----------------
        static SlidingDoorPair BuildTrainDoor()
        {
            var group = new GameObject("TrainDoor_Designated (2번 문)").transform;
            group.SetParent(edu);
            var basic = Find("TrainDoor_2", t => t.Find("Leaf_Left") && t.Find("Leaf_Right"));
            if (basic) return BuildTrainDoorFromLeaves(group, basic);
            var parts = All().Select(t => t.GetComponent<MeshRenderer>()).Where(r => r && (r.name == "polySurface1240" || r.name == "Door_Window")
                && Mathf.Abs(r.bounds.center.z - DoorZ) < .1f && r.bounds.center.x > 14.5f).ToArray();
            if (parts.Length == 0) throw new System.Exception("train door meshes not found");
            var leaves = new EduConstrained[2];
            for (int side = 0; side < 2; side++)
            {
                var leaf = new GameObject(side == 0 ? "Leaf_A (-Z)" : "Leaf_B (+Z)").transform;
                leaf.SetParent(group);
                leaf.position = new Vector3(14.74f, 0, DoorZ);
                BoxCollider col = null;
                foreach (var r in parts)
                {
                    var mesh = SplitMesh(r.GetComponent<MeshFilter>().sharedMesh, r.transform, DoorZ, side == 0, $"TrainDoor2_{r.name}_{(side == 0 ? "A" : "B")}");
                    var g = new GameObject(r.name);
                    g.transform.SetParent(leaf);
                    g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    g.transform.localScale = r.transform.lossyScale;
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    g.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                    if (r.name == "polySurface1240") col = g.AddComponent<BoxCollider>();
                }
                var c = Constrained(leaf, EduConstrained.Mode.Slide, new Vector3(0, 0, side == 0 ? -1 : 1), 0, .66f, .66f, false, col);
                c.locked = true;
                Info(c, "열차 출입문", "잠금이 풀리면 {hand} Grip으로 문짝을 잡고 옆으로 밀기", "", .2f);
                leaves[side] = c;
            }
            foreach (var r in parts) r.gameObject.SetActive(false);
            var pair = group.gameObject.AddComponent<SlidingDoorPair>();
            pair.doorName = "열차 출입문"; pair.leafA = leaves[0]; pair.leafB = leaves[1]; pair.passWidth = .6f;
            pair.lockedMessage = "출입문이 잠겨 있습니다. 비상개방장치(하부 콕크 또는 상부 핸들)를 먼저 조작하세요.";
            Log($"train door split meshes {parts.Length}");
            return pair;
        }

        static Mesh SplitMesh(Mesh src, Transform tf, float centerZ, bool lower, string name)
        {
            var v = src.vertices; var n = src.normals; var tg = src.tangents; var uv = src.uv; var uv2 = src.uv2;
            var map = new Dictionary<int, int>();
            var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nuv = new List<Vector2>(); var nuv2 = new List<Vector2>();
            var subs = new List<List<int>>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var tris = src.GetTriangles(s); var outTris = new List<int>();
                for (int k = 0; k < tris.Length; k += 3)
                {
                    var c = tf.TransformPoint((v[tris[k]] + v[tris[k + 1]] + v[tris[k + 2]]) / 3f);
                    if ((c.z < centerZ) != lower) continue;
                    for (int j = 0; j < 3; j++)
                    {
                        int idx = tris[k + j];
                        if (!map.TryGetValue(idx, out int ni))
                        {
                            ni = nv.Count; map[idx] = ni; nv.Add(v[idx]);
                            if (n.Length > 0) nn.Add(n[idx]); if (tg.Length > 0) nt.Add(tg[idx]);
                            if (uv.Length > 0) nuv.Add(uv[idx]); if (uv2.Length > 0) nuv2.Add(uv2[idx]);
                        }
                        outTris.Add(ni);
                    }
                }
                subs.Add(outTris);
            }
            var m = new Mesh { indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(nv); if (nn.Count > 0) m.SetNormals(nn); if (nt.Count > 0) m.SetTangents(nt);
            if (nuv.Count > 0) m.SetUVs(0, nuv); if (nuv2.Count > 0) m.SetUVs(1, nuv2);
            m.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s);
            return EduMeshKit.Save(m, name);
        }

        // ---------------- 스크린도어 (열차 쪽 비상 손잡이로 문짝마다 잠금 해제) ----------------
        static SlidingDoorPair BuildScreenDoor()
        {
            var psd = Need(Find("PlatformScreenDoors", t => t.parent && t.parent.name == "Platform" && Mathf.Abs(t.position.z - DoorZ) < .1f), "PSD 2");
            ClearStatic(psd.gameObject);
            var pair = psd.gameObject.AddComponent<SlidingDoorPair>();
            pair.doorName = "스크린도어"; pair.passWidth = .6f;
            pair.autoOpenOnLeafUnlock = .65f; // 레버를 당기면 문짝이 스스로 지나갈 만큼 열림 (사용자 요청: 적당히 쉽게)
            pair.lockedMessage = "스크린도어는 열차 문과 따로 잠겨 있습니다. 문짝의 열차 쪽 비상 손잡이를 당기세요.";
            var leaves = new[] { psd.Find("DoorLeft"), psd.Find("DoorRight") };
            for (int i = 0; i < 2; i++)
            {
                var leaf = leaves[i];
                var c = Constrained(leaf, EduConstrained.Mode.Slide, new Vector3(i == 0 ? -1 : 1, 0, 0), 0, .86f, .86f, false, leaf.GetComponent<BoxCollider>());
                c.locked = true;
                Info(c, "스크린도어 문짝", "잠금이 풀리면 {hand} Grip으로 잡고 옆으로 밀기", "", .2f);
                var h = leaf.Find("TracksideHandle");
                foreach (var col in h.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
                var box = BoxFromRenderers(h);
                box.size += new Vector3(.02f, .02f, .02f);
                var hc = Constrained(h, EduConstrained.Mode.Slide, new Vector3(0, 0, 1), 0, .05f, .02f, true, box);
                Info(hc, "스크린도어 비상 손잡이 (수동개방레버)", "{hand} Grip으로 잡고 몸 쪽으로 당기기", "", .15f);
                UnityEventTools.AddIntPersistentListener(hc.onCompleted, pair.UnlockLeaf, i);
                if (i == 0) pair.leafA = c; else pair.leafB = c;
            }
            return pair;
        }

        static void BuildBlockers()
        {
            var parent = new GameObject("Blockers (보이지 않는 벽·발판)").transform; parent.SetParent(edu);
            // 스크린도어 고정부
            var edges = new List<float> { -9.45f };
            foreach (float z in Stops) { edges.Add(z - .88f); edges.Add(z + .88f); }
            edges.Add(14.55f);
            for (int k = 0; k < edges.Count; k += 2)
                Box(parent, "PSD_FixedWall", new Vector3(15.16f, 1.2f, (edges[k] + edges[k + 1]) / 2), new Vector3(.1f, 2.4f, edges[k + 1] - edges[k]));
            // 지정 문이 아닌 출입문은 닫힌 상태로 고정
            foreach (float z in Stops.Where(z => Mathf.Abs(z - DoorZ) > .1f))
                Box(parent, "ClosedTrainDoor", new Vector3(14.78f, 1.1f, z), new Vector3(.06f, 2.2f, 1.5f));
            // 열차와 승강장 사이 틈 발판
            Box(parent, "DoorGapStep", new Vector3(14.95f, -.05f, DoorZ), new Vector3(.36f, .11f, 1.4f));
            // 계단: 디딤판 모서리를 잇는 보이지 않는 경사면 (계단 모양은 그대로)
            const float rise = .162f, run = .314f, st = .365f, F = .0058f, wallX = 20.8f, centerZ = 2.543f; const int count = 18;
            float x0 = wallX + st - run, y0 = F, x1 = wallX + st + (count - 1) * run, y1 = F + rise * count;
            var a = new Vector3(x0, y0, centerZ); var b = new Vector3(x1, y1, centerZ);
            var rot = Quaternion.Euler(0, 0, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg);
            var ramp = Box(parent, "StairRamp", (a + b) / 2 - rot * Vector3.up * .05f, new Vector3(Vector3.Distance(a, b) + .02f, .1f, 3.2f));
            ramp.transform.rotation = rot;
        }

        static BoxCollider Box(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var g = new GameObject(name, typeof(BoxCollider));
            g.transform.SetParent(parent); g.transform.position = pos;
            var b = g.GetComponent<BoxCollider>(); b.size = size;
            return b;
        }

        // ---------------- 비상개방장치 (지정 문) ----------------
        static Transform NearestTo(string name, float z) => All().Where(t => t.name == name).OrderBy(t => Mathf.Abs(t.position.z - z)).First();

        static EmergencyReleaseDevice BuildSeatCock(SlidingDoorPair door)
        {
            var t = NearestTo("SeatCock", DoorZ);
            ClearStatic(t.gameObject);
            var hinge = t.Find("HingePivot");
            var cover = Constrained(hinge, EduConstrained.Mode.Rotate, Vector3.right, 0, 110, 70, false, hinge.Find("Cover/Enamel").GetComponent<Collider>());
            Info(cover, "하부 비상콕크 덮개 (좌석 아래)", "{hand} Grip으로 잡고 아래쪽을 몸 쪽으로 당겨 열기", "", .75f);
            var leverT = t.Find("LeverPivot");
            // 수평 손잡이: 안쪽(벽과 나란한 위치)에서 몸 쪽으로 90° 당겨 돌린다 (세로축 회전)            
            var lever = Constrained(leverT, EduConstrained.Mode.Rotate, Vector3.down, 0, 90, 75, true, leverT.Find("CockHandle").GetComponent<Collider>());
            lever.useTwist = false; lever.completeEitherWay = false;
            Info(lever, "하부 비상콕크 레버", "{hand} Grip으로 수평 손잡이를 잡고 몸 쪽으로 당겨 90° 돌리기", "", .75f);
            var dev = t.gameObject.AddComponent<EmergencyReleaseDevice>();
            dev.kind = EmergencyReleaseDevice.Kind.LowerCock; dev.deviceName = "하부 비상콕크";
            dev.cover = cover; dev.lever = lever; dev.door = door;
            return dev;
        }

        static EmergencyReleaseDevice BuildDial(SlidingDoorPair door)
        {
            var t = NearestTo("EmergencyDial", DoorZ);
            ClearStatic(t.gameObject);
            var cp = t.Find("CoverPivot");
            var cover = Constrained(cp, EduConstrained.Mode.Rotate, Vector3.right, 0, 110, 70, false,
                cp.Find("Cover/Front").GetComponent<Collider>(), cp.Find("Cover/LiftGrip").GetComponent<Collider>());
            Info(cover, "상부 비상핸들 덮개 (출입문 옆 위쪽)", "{hand} Grip으로 아래 손잡이를 잡고 위로 들어 올리기", "", .2f);
            var hp = t.Find("HandlePivot");
            var handle = Constrained(hp, EduConstrained.Mode.Rotate, Vector3.forward, -90, 90, 75, true, hp.Find("RotaryHandle/Handle").GetComponent<Collider>());
            handle.useTwist = true; handle.completeEitherWay = true;
            Info(handle, "상부 비상핸들", "{hand} Grip으로 잡고 화살표 방향으로 90° 돌리기", "", .18f);
            var dev = t.gameObject.AddComponent<EmergencyReleaseDevice>();
            dev.kind = EmergencyReleaseDevice.Kind.UpperHandle; dev.deviceName = "상부 비상핸들";
            dev.cover = cover; dev.lever = handle; dev.door = door;
            return dev;
        }

        // ---------------- 비상인터폰 ----------------
        static IntercomDevice BuildIntercom(Kind kind)
        {
            var t = Need(Find("EmergencyIntercom"), "intercom");
            // 이 씬 사본에서만 프리팹 연결을 풀어 호출 버튼을 본체로 옮긴다 (원본 프리팹은 그대로)
            var outer = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
            if (outer) PrefabUtility.UnpackPrefabInstance(outer, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            ClearStatic(t.gameObject);
            // 덮개 없이 앞면 호출 버튼을 바로 누른다 (사용자 요청). 덮개는 닫힌 앞판 모양으로만 남는다.
            var cp = t.Find("CoverPivot");
            foreach (var col in cp.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            var btn = cp.Find("Cover/CallButton");
            var bcol = btn.GetComponent<BoxCollider>(); bcol.enabled = true; bcol.size = Vector3.Max(bcol.size * 1.6f, new Vector3(.05f, .05f, .03f));
            var simple = btn.gameObject.AddComponent<XRSimpleInteractable>();
            simple.colliders.Clear(); simple.colliders.Add(bcol);
            Info(simple, "인터폰 호출 버튼", "{hand} Grip으로 누르기", "", .15f);            var dev = t.gameObject.AddComponent<IntercomDevice>();
            dev.cover = null; dev.callButton = simple; dev.buttonCap = btn;
            var sp = t.gameObject.AddComponent<AudioSource>(); sp.playOnAwake = false; sp.spatialBlend = .8f; sp.maxDistance = 8;
            dev.speaker = sp;
            switch (kind)
            {
                case Kind.Practice:
                    dev.reportLine = "(나) 기관사님, 연습 호출입니다. 들리십니까?";
                    dev.driverLines = new[] { "(기관사) 네, 잘 들립니다.", "(기관사) 실제 상황에서는 몇 번째 칸인지와 상황을 짧게 말해 주세요." };
                    break;
                case Kind.Blackout:
                    dev.reportLine = "(나) 기관사님, 역에 정차한 상태에서 역 전체가 정전되었습니다. 어떻게 해야 하나요?";
                    dev.driverLines = new[]
                    {
                        "(기관사) 확인했습니다. 열차는 역에 완전히 정차했고 스크린도어와 위치가 맞습니다.",
                        "(기관사) 계단 정면 출입문을 비상개방장치로 열고, 스크린도어 비상 손잡이로 승강장에 나가 계단으로 대피하십시오.",
                        "(기관사) 선로로는 내려가지 마십시오.",
                    };
                    break;
                default:
                    dev.reportLine = "(나) 승강장 기둥 뒤에 작은 불이 났습니다.";
                    dev.driverLines = new[] { "(기관사) 역 직원에게 전달했습니다. 안전을 먼저 확보하며 행동하세요." };
                    break;
            }
            return dev;
        }

        // ---------------- 소화기 ----------------
        static ExtinguisherTool BuildExtinguisher()
        {
            var t = Need(Find("Extinguisher", x => x.parent && x.parent.name == "StationMount"), "extinguisher");
            ClearStatic(t.parent.parent.gameObject);
            var strap = t.parent.Find("RetainingStrap");
            if (strap) foreach (var c in strap.GetComponents<Collider>()) c.enabled = false;
            var rb = Ensure<Rigidbody>(t.gameObject); rb.isKinematic = true; rb.useGravity = false; rb.mass = 3.5f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = t.gameObject.AddComponent<XRGrabInteractable>();
            EduMaskBuilder.ConfigureGrab(grab, t.GetComponent<BoxCollider>(), t.Find("GripAnchor"));
            grab.retainTransformParent = false;
            Info(grab, "분말 소화기", "{hand} Grip으로 손잡이를 잡아 들기", "", .2f);

            var pinT = t.Find("SafetyPin");
            var prb = Ensure<Rigidbody>(pinT.gameObject); prb.isKinematic = true; prb.useGravity = false; prb.mass = .02f;
            var pgrab = pinT.gameObject.AddComponent<XRGrabInteractable>();
            var pcol = pinT.GetComponent<BoxCollider>(); pcol.size = Vector3.Max(pcol.size, new Vector3(.05f, .05f, .05f));
            EduMaskBuilder.ConfigureGrab(pgrab, pcol, null);
            var pin = pinT.gameObject.AddComponent<EduPullPart>();
            pin.partName = "안전핀"; pin.owner = grab; pin.pullDistance = .06f; pin.ownerNotHeldMessage = "소화기 본체를 먼저 다른 손으로 드세요.";
            Info(pin, "소화기 안전핀", "소화기를 든 반대 손 {hand} Grip으로 링을 잡아 당기기", "", .12f);

            // 두 손 사용: 반대 손으로 호스 끝 노즐을 잡으면 노즐이 그 손을 따라가고 호스(LineRenderer)가 늘어난다
            var hoseMat = EduMeshKit.Lit("Ext_Hose", new Color(.05f, .05f, .05f), .3f);
            var nozzleMat = EduMeshKit.Lit("Ext_Nozzle", new Color(.15f, .15f, .16f), .5f, .3f);
            var storedNozzle = t.Find("Hose/Nozzle");
            var ng = new GameObject("NozzleGrip").transform; ng.SetParent(t, false);
            ng.position = storedNozzle ? storedNozzle.GetComponent<Renderer>().bounds.center : t.TransformPoint(new Vector3(-.097f, .146f, -.014f));
            var ngc = ng.gameObject.AddComponent<SphereCollider>(); ngc.radius = .06f;
            var nozzleGrip = ng.gameObject.AddComponent<XRSimpleInteractable>();
            nozzleGrip.colliders.Clear(); nozzleGrip.colliders.Add(ngc);
            Info(nozzleGrip, "소화기 노즐 (호스 끝)", "본체를 든 반대 손 {hand} Grip으로 잡고, 그 손 Trigger로 분사", "", .15f);
            // 손에 드는 노즐 (본체가 아닌 고정된 부모 아래: 손 위치를 그대로 따라감)
            var held = new GameObject("HeldNozzle (손에 든 노즐)").transform; held.SetParent(t.parent, false);
            EduMeshKit.Part(held, "Nozzle", EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, 0, -.11f), new Vector3(0, 0, .04f), .016f, 12, true, .009f), "Ext_HeldNozzle"), nozzleMat);
            EduMeshKit.Part(held, "Grip", EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, 0, -.11f), new Vector3(0, 0, -.06f), .022f, 12), "Ext_HeldNozzleGrip"), hoseMat);
            var tip = new GameObject("NozzleTip").transform; tip.SetParent(held, false); tip.localPosition = new Vector3(0, 0, .045f);
            var hr = new GameObject("HoseRoot").transform; hr.SetParent(t, false); hr.localPosition = new Vector3(-.04f, .417f, 0);
            var line = held.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = hoseMat; line.widthMultiplier = .022f; line.numCapVertices = 3; line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var tool = t.gameObject.AddComponent<ExtinguisherTool>();
            tool.pin = pin; tool.carryAttach = t.Find("GripAnchor"); tool.nozzleTip = tip;
            tool.storedHose = t.Find("Hose").gameObject;
            tool.nozzleGrip = nozzleGrip; tool.heldNozzle = held; tool.hoseLine = line; tool.hoseRoot = hr;
            tool.powder = Powder(tip);
            var sa = tip.gameObject.AddComponent<AudioSource>(); sa.playOnAwake = false; sa.spatialBlend = .7f; sa.volume = .45f;
            tool.sprayAudio = sa;
            return tool;
        }

        // 분사 모양은 기존 Scenarios 소화기(SubwayVR.Scenarios.ExtinguisherTool.BuildSpray)와 같은 설정·재질(P_Powder)을 쓴다:
        // 빠르게 뿜어져 나와 넓게 퍼지는 흰 분말 구름, 바닥·벽에 부딪히면 깔림
        static ParticleSystem Powder(Transform tip)
        {
            var g = new GameObject("Powder"); g.transform.SetParent(tip, false);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = true; main.duration = 1;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.55f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(.08f, .18f);
            main.startColor = new Color(.97f, .96f, .92f, .55f);
            main.gravityModifier = .12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 1500;
            var em = ps.emission; em.rateOverTime = 260;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 16 * .55f; sh.radius = .01f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .4f, 1, 5.5f));
            var vel = ps.limitVelocityOverLifetime; vel.enabled = true; vel.limit = 1.2f; vel.dampen = .12f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.9f, .9f, .88f), 1) },
                         new[] { new GradientAlphaKey(.7f, 0), new GradientAlphaKey(.35f, .5f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var cl = ps.collision; cl.enabled = true; cl.type = ParticleSystemCollisionType.World; cl.quality = ParticleSystemCollisionQuality.Low;
            cl.dampen = .6f; cl.bounce = .05f; cl.lifetimeLoss = .15f;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project_Subway/Scenarios/Materials/P_Powder.mat")
                               ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            r.sortingFudge = -2;            return ps;
        }

        static SprayTarget BuildSprayTarget()
        {
            var g = new GameObject("PracticeSprayTarget (분사 연습 표적)");
            g.transform.SetParent(edu);
            g.transform.SetPositionAndRotation(new Vector3(13.25f, .01f, 12.2f), Quaternion.Euler(0, 180, 0));
            var red = EduMeshKit.Lit("Target_Red", new Color(.85f, .15f, .1f), .3f, 0, new Color(.4f, .05f, .02f));
            var whiteM = EduMeshKit.Lit("Target_White", new Color(.95f, .95f, .95f), .3f);
            var pole = EduMeshKit.Lit("Target_Pole", new Color(.3f, .3f, .32f), .4f, .5f);
            EduMeshKit.Part(g.transform, "Base", EduMeshKit.Save(EduMeshKit.Cylinder(Vector3.zero, new Vector3(0, .03f, 0), .22f, 20), "Target_Base"), pole);
            EduMeshKit.Part(g.transform, "Pole", EduMeshKit.Save(EduMeshKit.Cylinder(Vector3.zero, new Vector3(0, .9f, 0), .02f, 10), "Target_PoleMesh"), pole);
            var board = EduMeshKit.Part(g.transform, "Ring", EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, .32f, -.03f), new Vector3(0, .32f, -.01f), .22f, 24), "Target_Ring"), whiteM);
            var bull = EduMeshKit.Part(g.transform, "Bull", EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, .32f, -.035f), new Vector3(0, .32f, -.03f), .12f, 24), "Target_Bull"), red);
            var bar = new GameObject("FillBar").transform; bar.SetParent(g.transform, false); bar.localPosition = new Vector3(-.2f, .8f, -.04f);
            var barBack = EduMeshKit.Part(g.transform, "FillBack", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, .8f, -.035f), new Vector3(.42f, .05f, .01f)), "Target_FillBack"), pole);
            EduMeshKit.Part(bar, "Fill", EduMeshKit.Save(EduMeshKit.Box(new Vector3(.2f, 0, -.005f), new Vector3(.4f, .04f, .01f)), "Target_Fill"), EduMeshKit.Lit("Target_Fill", new Color(.2f, .9f, .3f), .3f, 0, new Color(.1f, .5f, .15f)));
            bar.localScale = new Vector3(0, 1, 1);
            var trig = new GameObject("AimZone").AddComponent<BoxCollider>();
            trig.transform.SetParent(g.transform, false); trig.center = new Vector3(0, .32f, -.05f); trig.size = new Vector3(.45f, .45f, .25f); trig.isTrigger = true;
            var st = g.AddComponent<SprayTarget>(); st.requiredSprayTime = 2f; st.fillBar = bar; st.indicator = bull.GetComponent<Renderer>();
            Label(g.transform, "분사 연습 표적\n불의 아랫부분(뿌리)을 겨누듯 가운데를 조준", new Vector3(0, 1.0f, -.04f), 0, .5f);
            return st;
        }

        /// <summary>월드에 붙는 작은 안내판 (한글 폰트 포함)</summary>
        static void Label(Transform parent, string text, Vector3 localPos, float localYaw, float width, int size = 28, Color? bg = null)
        {
            var g = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos; g.transform.localRotation = Quaternion.Euler(0, localYaw, 0);
            var rt = g.GetComponent<RectTransform>(); rt.sizeDelta = new Vector2(width * 1000, 170); rt.localScale = Vector3.one * .001f;
            g.GetComponent<Canvas>().additionalShaderChannels = AdditionalCanvasShaderChannels.None;
            g.AddComponent<UnityEngine.UI.CanvasScaler>().dynamicPixelsPerUnit = 3;
            g.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var img = new GameObject("Back", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            img.transform.SetParent(g.transform, false);
            img.GetComponent<RectTransform>().sizeDelta = rt.sizeDelta;
            img.GetComponent<UnityEngine.UI.Image>().color = bg ?? new Color(0, 0, 0, .7f);
            var tg = new GameObject("Text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            tg.transform.SetParent(g.transform, false);
            tg.GetComponent<RectTransform>().sizeDelta = rt.sizeDelta - new Vector2(16, 8);
            var t = tg.GetComponent<TMPro.TextMeshProUGUI>();
            t.textWrappingMode = TMPro.TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = size >= 30 ? 40 : 32;
            t.font = EduFont.Get(); t.fontSize = size >= 30 ? 40 : 32; t.alignment = TMPro.TextAlignmentOptions.Center; t.color = Color.white; t.text = text; t.raycastTarget = false;
        }

        // ---------------- 비상조명등함 + 손전등 ----------------
        static (EduConstrained, FlashlightTool[]) BuildLampCabinet()
        {
            var cab = Need(Find("EmergencyLightCabinet"), "lamp cabinet");
            ClearStatic(cab.gameObject);
            var pp = cab.Find("PanelPivot");
            var panel = Constrained(pp, EduConstrained.Mode.Rotate, Vector3.right, 0, 115, 65, false,
                pp.Find("FrontAcrylicPanel").GetComponent<Collider>(), pp.Find("LiftTab").GetComponent<Collider>());
            Info(panel, "비상조명등함 덮개", "{hand} Grip으로 아래 손잡이를 잡고 위로 들어 올리기", "", .2f);
            var lensMat = EduMeshKit.Lit("Flashlight_Lens", new Color(.75f, .75f, .7f), .8f, 0, Color.black);
            lensMat.EnableKeyword("_EMISSION");
            var lamps = new List<FlashlightTool>();
            foreach (var lt in cab.Cast<Transform>().Where(x => x.name.StartsWith("Lamp_")).ToArray())
            {
                // 원본 프리팹에 켜진 채 들어 있는 조명(Beam)·발광 렌즈는 끈다 → 손전등은 Trigger로만 켜짐
                foreach (var ol in lt.GetComponentsInChildren<Light>(true).ToArray()) { Log($"lamp: removed prefab light {ol.name} (enabled={ol.enabled})"); Object.DestroyImmediate(ol.gameObject); }
                var rb = Ensure<Rigidbody>(lt.gameObject); rb.isKinematic = true; rb.useGravity = false; rb.mass = .6f; rb.interpolation = RigidbodyInterpolation.Interpolate;
                var att = new GameObject("EduGrip").transform; att.SetParent(lt, false);
                att.position = lt.Find("GripAnchor").position;
                att.localRotation = Quaternion.Euler(-90, 0, 0); // 손 앞쪽 = 손전등 렌즈 방향
                var grab = lt.gameObject.AddComponent<XRGrabInteractable>();
                EduMaskBuilder.ConfigureGrab(grab, lt.GetComponent<BoxCollider>(), att);
                grab.retainTransformParent = false;
                var lk = lt.gameObject.AddComponent<EduLock>(); lk.requires = panel; lk.message = "비상조명등함 덮개를 먼저 들어 올리세요.";
                var beamGo = new GameObject("Beam", typeof(Light)); beamGo.transform.SetParent(lt, false);
                beamGo.transform.localPosition = new Vector3(0, .27f, 0); beamGo.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                var l = beamGo.GetComponent<Light>(); l.type = LightType.Spot; l.range = 16; l.spotAngle = 44; l.innerSpotAngle = 20; l.intensity = 5; l.color = new Color(1, .96f, .86f); l.shadows = LightShadows.None; l.enabled = false;
                var lens = lt.Find("Lens").GetComponent<Renderer>(); lens.sharedMaterial = lensMat;
                var f = lt.gameObject.AddComponent<FlashlightTool>(); f.beam = l; f.lens = lens;
                Info(f, "휴대용 비상조명등 (손전등)", "{hand} Grip으로 꺼내기", "{hand} Trigger: 켜기/끄기", .2f);
                lamps.Add(f);
            }
            // 어두울 때 찾을 수 있게 작은 표시등
            var ind = new GameObject("CabinetIndicatorLight", typeof(Light)); ind.transform.SetParent(edu);
            ind.transform.position = cab.position + new Vector3(-.35f, .45f, 0);
            var il = ind.GetComponent<Light>(); il.type = LightType.Point; il.range = 1.2f; il.intensity = .25f; il.color = new Color(1f, .85f, .55f); il.shadows = LightShadows.None;
            return (panel, lamps.ToArray());
        }

        // ---------------- 구호용품 보관함 + 실제 사용 마스크 ----------------
        static (EscapeMask, EduConstrained) BuildReliefCabinet(EduMaskVision vision)
        {
            // Scenarios 씬에 이미 놓여 있는 비상용품함(StationEmergencyProps/EmergencySuppliesCabinet)을 그대로 쓴다.
            var cab = Need(imported.Find("StationEmergencyProps/EmergencySuppliesCabinet"), "scenario supplies cabinet").gameObject;
            ClearStatic(cab);
            // 사용자 요청: 승강장 오른쪽 끝(열차에서 내려 벽을 볼 때 오른쪽, -Z 끝)으로 옮김
            var cp = cab.transform.position; cab.transform.position = new Vector3(cp.x, cp.y, CabinetZ);
            Log($"supplies cabinet moved z {cp.z:F2} -> {CabinetZ:F2}");
            EduConstrained SlideDoor(string n, string label)
            {
                var t = cab.transform.Find(n);
                var (axis, mn, mx) = propSlides.TryGetValue(t, out var d) ? d : (Vector3.right, 0f, .55f);
                var dc = Constrained(t, EduConstrained.Mode.Slide, axis, mn, mx, mx * .6f, false, BoxFromRenderers(t));
                Info(dc, label, "{hand} Grip으로 문을 잡고 옆으로 밀어 열기", "", .2f);
                return dc;
            }
            var doorL = SlideDoor("SlidingDoor_Up_L", "비상용품함 위 칸 문");
            SlideDoor("SlidingDoor_Up_R", "비상용품함 위 칸 문");
            Log($"supplies cabinet: slide data from scenario {propSlides.Count}");
            // 안이 보이는 유리문 (참고사진 01)
            var glass = EduMeshKit.Transparent("Edu_CabinetGlass", new Color(.85f, .93f, 1f, .10f), .95f);
            foreach (var g in cab.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Glass")) g.sharedMaterial = glass;
            foreach (var fr in cab.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Frame" && r.transform.parent && r.transform.parent.name.StartsWith("SlidingDoor_Up")).ToArray())
            {
                var mb0 = fr.GetComponent<MeshFilter>().sharedMesh.bounds;
                var sz = mb0.size; var ce = mb0.center; const float w = .035f;
                var parts = new List<(Mesh, Matrix4x4)>
                {
                    (EduMeshKit.Box(ce + new Vector3(0, sz.y / 2 - w / 2, 0), new Vector3(sz.x, w, Mathf.Max(sz.z, .012f))), Matrix4x4.identity),
                    (EduMeshKit.Box(ce - new Vector3(0, sz.y / 2 - w / 2, 0), new Vector3(sz.x, w, Mathf.Max(sz.z, .012f))), Matrix4x4.identity),
                    (EduMeshKit.Box(ce + new Vector3(sz.x / 2 - w / 2, 0, 0), new Vector3(w, sz.y, Mathf.Max(sz.z, .012f))), Matrix4x4.identity),
                    (EduMeshKit.Box(ce - new Vector3(sz.x / 2 - w / 2, 0, 0), new Vector3(w, sz.y, Mathf.Max(sz.z, .012f))), Matrix4x4.identity),
                };
                var ci = parts.Select(p => new CombineInstance { mesh = p.Item1, transform = p.Item2 }).ToArray();
                var border = new Mesh(); border.CombineMeshes(ci, true, true);
                foreach (var p in parts) Object.DestroyImmediate(p.Item1);
                fr.GetComponent<MeshFilter>().sharedMesh = EduMeshKit.Save(border, "ReliefCabinet_DoorBorder_" + (sz.x > sz.z ? "X" : "Z"));
            }
            var masks = cab.transform.Find("SmokeMasks");
            // 훈련용 마스크를 놓을 칸: 아래 줄 포장(1_x)의 바닥 ~ 위 줄 포장(0_x)의 바닥 사이
            float rowFloor = Bounds(masks.Find("SmokeMask_1_0")).min.y, rowTop = Bounds(masks.Find("SmokeMask_0_0")).min.y - .02f;
            foreach (var n in new[] { "SmokeMask_1_0", "SmokeMask_1_1" }) masks.Find(n).gameObject.SetActive(false);
            // 밀봉 포장 상태의 마스크(실제 보관 모습) 2개는 잡아볼 수만 있음
            foreach (var n in new[] { "SmokeMask_0_0", "SmokeMask_0_1" })
            {
                var pt = masks.Find(n);
                var rb = Ensure<Rigidbody>(pt.gameObject); rb.isKinematic = true; rb.useGravity = false; rb.mass = .3f;
                var g = pt.gameObject.AddComponent<XRGrabInteractable>();
                EduMaskBuilder.ConfigureGrab(g, BoxFromRenderers(pt), null);
                g.useDynamicAttach = true; g.retainTransformParent = false;
                var lk = pt.gameObject.AddComponent<EduLock>(); lk.requires = doorL; lk.message = "보관함 문을 먼저 여세요.";
                Info(g, "밀봉 포장된 마스크 (실제 보관 상태)", "실제 마스크는 밀봉 포장되어 있어 먼저 뜯어야 합니다. 훈련에서는 아래 칸의 개봉된 훈련용 마스크를 씁니다.", "", .2f);
            }
            var maskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EduMaskBuilder.PrefabPath);
            var mg = (GameObject)PrefabUtility.InstantiatePrefab(maskPrefab, scene);
            mg.transform.SetParent(cab.transform, false);
            // 아래 줄 첫 두 포장 자리(위 칸 문 뒤)에 훈련용 마스크를 둔다
            var slot = Bounds(masks.Find("SmokeMask_1_0")); slot.Encapsulate(Bounds(masks.Find("SmokeMask_1_1")));
            mg.transform.position = slot.center;
            mg.transform.rotation = cab.transform.rotation; // 창·정화통이 보관함 앞쪽(유리문)을 향하게
            // 칸 높이에 맞춰 크기·높이 조정 (보관함 선반을 뚫지 않게)
            var mb = Bounds(mg.transform);
            float fit = Mathf.Min(1f, (rowTop - rowFloor) / mb.size.y);
            mg.transform.localScale *= fit;
            mb = Bounds(mg.transform);
            mg.transform.position += Vector3.up * (rowFloor + .005f - mb.min.y);
            mb = Bounds(mg.transform);
            foreach (Transform pouch in masks)
                if (pouch.name.StartsWith("SmokeMask_1_") && pouch.gameObject.activeSelf && Bounds(pouch).Intersects(mb)) pouch.gameObject.SetActive(false);
            Log($"mask in cabinet: scale {mg.transform.lossyScale.x:F2}, row {rowFloor:F2}~{rowTop:F2}");
            var mask = mg.GetComponent<EscapeMask>();
            mask.vision = vision;
            var mlock = mg.GetComponent<EduLock>(); mlock.requires = doorL;
            PrefabUtility.RecordPrefabInstancePropertyModifications(mask);
            PrefabUtility.RecordPrefabInstancePropertyModifications(mlock);

            var lbl = new GameObject("TrainingMaskLabelAnchor").transform; lbl.SetParent(cab.transform, false);
            // (마스크 옆 "훈련용 마스크" 설명표는 사용자 요청으로 뺌)
            Object.DestroyImmediate(lbl.gameObject);
            return (mask, doorL);
        }

        // ---------------- 작은 화재 (챕터 2) ----------------
        static (SmallFire, GameObject) BuildFire()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefab);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // 기존 시나리오용 스크립트(독성·HP 등과 연결될 수 있는 것)는 제거하고 시각 요소만 사용
            foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>(true).ToArray()) { Log("fire: removed old " + mb.GetType().Name); Object.DestroyImmediate(mb); }
            g.name = "SmallFire (기둥 뒤 작은 불)";
            g.transform.SetParent(edu);
            g.transform.position = new Vector3(18.35f, .01f, 10.75f);
            var fire = g.AddComponent<SmallFire>();
            var flames = new List<ParticleSystem>();
            foreach (var n in new[] { "Flames", "Embers" }) { var p = g.transform.Find(n); if (p) flames.Add(p.GetComponent<ParticleSystem>()); }
            fire.flames = flames.ToArray();
            var sm = g.transform.Find("Smoke"); fire.smoke = sm ? sm.GetComponent<ParticleSystem>() : null;
            var fl = g.transform.Find("FireLight"); fire.fireLight = fl ? fl.GetComponent<Light>() : null;
            if (fire.fireLight) { fire.fireLight.shadows = LightShadows.None; }
            var baseT = new GameObject("FireBase (조준 목표)").AddComponent<BoxCollider>();
            baseT.transform.SetParent(g.transform, false); baseT.center = new Vector3(0, .18f, 0); baseT.size = new Vector3(.7f, .38f, .7f); baseT.isTrigger = true;
            fire.target = baseT;
            var cr = g.AddComponent<AudioSource>(); cr.playOnAwake = false; cr.spatialBlend = 1; cr.maxDistance = 10; cr.volume = .35f;
            fire.crackle = cr;
            fire.requiredSprayTime = 4f;

            // 진압 위치 바닥 표시 (연기 밖, 계단 쪽 퇴로를 등진 위치)
            var marker = new GameObject("SprayPositionMarker");
            marker.transform.SetParent(edu); marker.transform.position = new Vector3(17.3f, .012f, 9.0f);
            var ring = EduMeshKit.Save(EduMeshKit.Torus(Vector3.zero, .38f, .38f, .025f, 0, 360, 32, 6), "SprayMarker_Ring");
            EduMeshKit.Part(marker.transform, "Ring", ring, EduMeshKit.Lit("SprayMarker_Glow", new Color(1f, .6f, .1f), .3f, 0, new Color(1.2f, .6f, .1f)));
            Label(marker.transform, "진압 위치 — 퇴로(계단 쪽)를 등지고 불의 아랫부분 조준", new Vector3(0, 1.0f, -.35f), 20, .62f, 24);
            return (fire, marker);
        }

        // ---------------- 조명: 정전 ----------------
        static void Blackout(bool fire)
        {
            var lighting = scene.GetRootGameObjects().First(g => g.name.Contains("Lighting"));
            int off = 0, dim = 0;
            foreach (var l in lighting.GetComponentsInChildren<Light>(true))
            {
                bool trainLight = l.name == "Ceiling light" && Mathf.Abs(l.transform.position.x - 13.25f) < .1f;
                if (trainLight && (Mathf.Abs(l.transform.position.z - 4f) < .1f || Mathf.Abs(l.transform.position.z - 13.75f) < .1f))
                { l.intensity *= .22f; l.color = new Color(1f, .9f, .75f); dim++; }
                else { l.enabled = false; off++; }
            }
            Log($"lights off {off}, train minimal {dim}");
            // 열차 천장 조명 패널(발광 재질)도 어둡게
            var dimMat = EduMeshKit.Lit("Edu_TrainLightPanel_Dim", new Color(.55f, .55f, .52f), .5f, 0, new Color(.18f, .17f, .15f));
            foreach (var r in All().Select(t => t.GetComponent<Renderer>()).Where(r => r && r.sharedMaterials.Any(m => m && m.name == "Car_Train1009")))
                r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name == "Car_Train1009" ? dimMat : m).ToArray();
            // 소화전·발신기 위치 표시등은 비상전원으로 항상 켜져 있다 (빨간 발광 + 작은 빨간 빛)
            var redLamp = UnlitLamp("Edu_HydrantIndicator_On", new Color(1f, .16f, .1f)); // 조명과 상관없이 항상 밝은 빨강
            int lamps = 0;
            foreach (var t in All().Where(t => ((t.name == "Indicator" || t.name == "Indicator cap") && HasAncestor(t, "IndoorHydrant")) || HasAncestor(t, "IndicatorLamp")).ToArray())
            {
                var r = t.GetComponent<Renderer>(); if (!r) continue;
                r.sharedMaterials = r.sharedMaterials.Select(_ => redLamp).ToArray();
                if (t.name != "Indicator") continue; // 빛은 표시등마다 하나만
                // 원본 표시등 앞에 빛나는 렌즈 원판을 덧붙인다 (원본 메시는 어둡게 보임)
                var capR = t.parent.Find("Indicator cap") ? t.parent.Find("Indicator cap").GetComponent<Renderer>() : r;
                var outDir = (capR.bounds.center - t.parent.Find("Annunciator").GetComponent<Renderer>().bounds.center); outDir = Vector3.ProjectOnPlane(outDir, Vector3.up).normalized;
                // 표시등 앞을 가리는 가장 바깥 면(앞판) 위치를 찾아 그 바로 앞에 렌즈를 둔다
                float front = Vector3.Dot(capR.bounds.max, outDir) > Vector3.Dot(capR.bounds.min, outDir) ? Vector3.Dot(capR.bounds.max, outDir) : Vector3.Dot(capR.bounds.min, outDir);
                var cc = capR.bounds.center;
                foreach (var rr in t.parent.GetComponentsInChildren<Renderer>())
                {
                    var b = rr.bounds; var side = Vector3.Cross(Vector3.up, outDir);
                    bool covers = cc.y > b.min.y && cc.y < b.max.y && Mathf.Abs(Vector3.Dot(cc - b.center, side)) < Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(side.x), 0, Mathf.Abs(side.z))));
                    var door = t.parent.Find("Door");
                    if (!covers || (door && rr.transform.IsChildOf(door)) || rr.name == "Annunciator" && false) continue;
                    front = Mathf.Max(front, Mathf.Max(Vector3.Dot(b.min, outDir), Vector3.Dot(b.max, outDir)));
                }
                var lensC = cc + outDir * (front - Vector3.Dot(cc, outDir) + .002f);
                Log($"indicator lens front offset {front - Vector3.Dot(cc, outDir):F3}");
                var lens = new GameObject("IndicatorLens_On (표시등 켜짐)").transform; lens.SetParent(t.parent, true);
                lens.position = lensC; lens.rotation = Quaternion.LookRotation(outDir);
                EduMeshKit.Part(lens, "Lens", EduMeshKit.Save(EduMeshKit.Cylinder(Vector3.zero, new Vector3(0, 0, .006f), .05f, 24), "Edu_IndicatorLens"), redLamp);
                var lg = new GameObject("IndicatorGlow (표시등)", typeof(Light)); lg.transform.SetParent(t.name == "Indicator" ? t : t.parent, false);
                lg.transform.position = r.bounds.center;
                var ll = lg.GetComponent<Light>(); ll.type = LightType.Point; ll.range = .6f; ll.intensity = .2f; ll.color = new Color(1f, .15f, .1f); ll.shadows = LightShadows.None;
                lamps++;
            }
            Log($"indicator lamps on {lamps}");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = fire ? new Color(.03f, .028f, .03f) : new Color(.022f, .024f, .03f);
            RenderSettings.reflectionIntensity = .15f;
        }

        // ---------------- 역사 정리 (모든 씬) ----------------
        static void StationDressing()
        {
            // 1) 쓰지 않는 역사 소품 제거 (사용자 요청): AED, 화재 안내 포스터, SOS 전화·소화기 기둥
            int removed = 0;
            foreach (var n in new[] { "AEDStand", "FireInstructionPoster", "SOSPhoneExtinguisherColumn" })
            {
                var t = imported.Find("StationEmergencyProps/" + n);
                if (t) { Object.DestroyImmediate(t.gameObject); removed++; }
            }
            // 2) 역 이름: 왼쪽 상상, 오른쪽 부기 (원본 텍스처는 두고 교육용 사본 사용)
            var stTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Project_Subway/Education/Textures/Edu_Station.png");
            int signs = 0;
            if (stTex)
            {
                Material stMat = null;
                foreach (var r in All().Select(t => t.GetComponent<Renderer>()).Where(r => r && r.sharedMaterials.Any(m => m && m.name == "Sign_Station")).ToArray())
                {
                    if (!stMat)
                    {
                        var src = r.sharedMaterials.First(m => m && m.name == "Sign_Station");
                        string path = EduMeshKit.MatDir + "Edu_Sign_Station.mat";
                        stMat = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!stMat) { stMat = new Material(src); AssetDatabase.CreateAsset(stMat, path); } else stMat.CopyPropertiesFromMaterial(src);
                        stMat.SetTexture("_BaseMap", stTex); if (stMat.HasProperty("_MainTex")) stMat.SetTexture("_MainTex", stTex);
                        if (stMat.HasProperty("_EmissionMap")) stMat.SetTexture("_EmissionMap", stTex);
                        EditorUtility.SetDirty(stMat);
                    }
                    r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name == "Sign_Station" ? stMat : m).ToArray();
                    signs++;
                }
            }
            // 3) 바닥 비상유도등: 실제 사진 모양 (스테인리스 판 + 흰 발광면에 초록 화살표·비상구 그림), 항상 켜짐
            var guideTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Project_Subway/Education/Textures/Edu_FloorGuide.png");
            var lit = UnlitLamp("Edu_FloorGuide_Photo", Color.white); lit.SetTexture("_BaseMap", guideTex);
            var steel = EduMeshKit.Lit("Edu_FloorGuide_Steel", new Color(.72f, .73f, .74f), .55f, .8f);
            var plate = EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, .004f, 0), new Vector3(.20f, .008f, .32f)), "Edu_FloorGuide_Plate");
            var face = EduMeshKit.Save(FloorQuad(.125f, .245f, .0085f), "Edu_FloorGuide_Face");
            int guides = 0;
            foreach (var g in All().Where(t => t.name == "FloorGuideLight").ToArray())
            {
                for (int i = g.childCount - 1; i >= 0; i--) Object.DestroyImmediate(g.GetChild(i).gameObject);
                foreach (var r in g.GetComponents<Renderer>()) r.enabled = false;
                EduMeshKit.Part(g, "Plate", plate, steel);
                EduMeshKit.Part(g, "Lit panel", face, lit); // 화살표가 이 물체의 앞(+Z), 즉 계단 쪽을 가리킴
                guides++;
            }
            // 4) 계단 유도·출구 표지는 항상 자체 발광 (연습 씬 포함)
            foreach (var n in new[] { "Exit Label", "Concourse exit" }) // 계단 입구 위 "나가는 곳"(Way Label·Overhead sign)은 켜지 않음 (사용자 요청)
                foreach (var t in All().Where(t => t.name == n).ToArray())
                {
                    var r = t.GetComponent<Renderer>(); if (!r) continue;
                    r.sharedMaterials = r.sharedMaterials.Select(m => UnlitSignCopy(m)).ToArray();
                }
            // 계단 입구 오른쪽(승강장에서 볼 때) 천장에 매단 사진 속 초록 비상구등, 화살표는 계단 쪽
            var sideSign = new GameObject("StairSideExitSign (비상구등)").transform; sideSign.SetParent(edu, false);
            sideSign.position = new Vector3(20.3f, 3.12f, .45f); // 몸체 윗면이 천장 루버 아래(약 3.33 m)에 닿음 sideSign.rotation = Quaternion.LookRotation(Vector3.forward); // 통로 방향(±Z)으로 양면, 화살표는 양쪽 모두 계단 쪽(+X)
            ExitSign(sideSign, "Edu_ExitSign_Left", Vector3.zero);
            // 5) 화재대피용품함(마스크 보관함) 위 비상등: 어두워도 함이 보이게 (항상 켜짐)
            var cab = imported.Find("StationEmergencyProps/EmergencySuppliesCabinet");
            if (cab)
            {
                var b = new Bounds(cab.position, Vector3.zero);
                foreach (var r in cab.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                var outDir = -cab.forward; if (Vector3.Dot(outDir, Vector3.left) < 0) outDir = cab.forward; // 승강장 쪽(-X)
                outDir = Vector3.ProjectOnPlane(outDir, Vector3.up).normalized;
                var lampRoot = new GameObject("CabinetEmergencyLamp (비상등)").transform; lampRoot.SetParent(cab, true);
                float frontX = Vector3.Dot(b.center, outDir) + Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(outDir.x), 0, Mathf.Abs(outDir.z))));
                lampRoot.position = new Vector3(0, b.max.y + .07f, 0) + new Vector3(b.center.x, 0, b.center.z) + outDir * (frontX - Vector3.Dot(b.center, outDir) - .06f);
                lampRoot.rotation = Quaternion.LookRotation(outDir);
                // 비상구등 자체는 계단 입구 오른쪽 벽으로 옮김 (사용자 요청). 함을 비추는 빛만 남김
                var ll = new GameObject("CabLampLight", typeof(Light)); ll.transform.SetParent(lampRoot, false);
                ll.transform.position = new Vector3(b.center.x, b.center.y + .2f, b.center.z) + outDir * (b.extents.x + .7f); // 함 앞 가운데에서 은은하게 (등 본체 없음)
                var l = ll.GetComponent<Light>(); l.type = LightType.Point; l.range = 1.6f; l.intensity = .1f; l.color = new Color(1f, .93f, .8f); l.shadows = LightShadows.None;
            }
            Log($"station dressing: removed {removed}, station signs {signs}, floor guides {guides}, cabinet lamp {(cab ? 1 : 0)}");
        }

        // 천장/벽 부착 비상구등: 흰 몸체 + 초록 발광 아크릴 판 (사진 텍스처, 항상 켜짐). 판 앞면은 부모의 +Z 쪽
        static void ExitSign(Transform parent, string tex, Vector3 at)
        {
            var root = new GameObject("ExitSign").transform; root.SetParent(parent, false); root.localPosition = at;
            var body = EduMeshKit.Lit("Edu_ExitSign_Body", new Color(.93f, .93f, .91f), .45f);
            EduMeshKit.Part(root, "Housing", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, .17f, -.01f), new Vector3(.44f, .07f, .07f)), "Edu_ExitSign_Housing"), body);
            var face = UnlitLamp("Edu_ExitSign_" + tex, Color.white);
            face.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Project_Subway/Education/Textures/" + tex + ".png"));
            EduMeshKit.Part(root, "Panel", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, -.015f, 0), new Vector3(.40f, .30f, .012f)), "Edu_ExitSign_PanelEdge"), UnlitLamp("Edu_ExitSign_Edge", new Color(.55f, 1f, .8f)));
            var q = FloorQuad(.39f, .29f, 0); var v = q.vertices; for (int i = 0; i < v.Length; i++) v[i] = new Vector3(-v[i].x, v[i].z - .015f, .0065f); q.vertices = v; q.triangles = new[] { 0, 2, 1, 0, 3, 2 }; q.RecalculateNormals(); q.RecalculateBounds();
            EduMeshKit.Part(root, "Face", EduMeshKit.Save(q, "Edu_ExitSign_Face"), face);
            // 뒷면: 좌우 반전 이미지 (앞에서 ←이면 뒤에서는 →, 둘 다 같은 곳을 가리킴)
            var back = UnlitLamp("Edu_ExitSign_" + tex + "_Back", Color.white);
            back.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Project_Subway/Education/Textures/" + (tex == "Edu_ExitSign_Left" ? "Edu_ExitSign_Right" : tex) + ".png"));
            var qb = FloorQuad(.39f, .29f, 0); var vb = qb.vertices; for (int i = 0; i < vb.Length; i++) vb[i] = new Vector3(vb[i].x, vb[i].z - .015f, -.0065f); qb.vertices = vb; qb.RecalculateNormals(); qb.RecalculateBounds();
            EduMeshKit.Part(root, "BackFace", EduMeshKit.Save(qb, "Edu_ExitSign_BackFace"), back);
            var g = new GameObject("ExitSignGlow", typeof(Light)); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(0, 0, .25f);
            var l = g.GetComponent<Light>(); l.type = LightType.Point; l.range = .8f; l.intensity = .02f; l.color = new Color(.3f, 1f, .6f); l.shadows = LightShadows.None;
        }

        static Mesh FloorQuad(float w, float l, float y)
        {
            var m = new Mesh();
            m.vertices = new[] { new Vector3(-w / 2, y, -l / 2), new Vector3(-w / 2, y, l / 2), new Vector3(w / 2, y, l / 2), new Vector3(w / 2, y, -l / 2) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
        internal static Material UnlitLamp(string name, Color c)
        {
            string path = EduMeshKit.MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh; m.SetColor("_BaseColor", c); m.SetFloat("_Cull", 0);
            EditorUtility.SetDirty(m);
            return m;
        }

        static bool HasAncestor(Transform t, string name) { for (var p = t; p; p = p.parent) if (p.name == name) return true; return false; }

        // 표지판 글씨를 조명과 무관하게 항상 보이게 (Lit 발광은 어두운 씬에서 거의 검게 나와 Unlit 사용)
        static Material UnlitSignCopy(Material m)
        {
            if (!m) return m;
            var baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            var u = UnlitLamp("Edu_UnlitSign_" + m.name.Replace("Edu_Emissive_", ""), baseCol * .9f);
            if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap"))
            {
                u.SetTexture("_BaseMap", m.GetTexture("_BaseMap"));
                u.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); u.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap"));
            }
            EditorUtility.SetDirty(u);
            return u;
        }

        static Material EmissiveCopy(Material m)
        {
            if (!m) return m;
            string path = EduMeshKit.MatDir + "Edu_Emissive_" + m.name + ".mat";
            var c = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!c) { c = new Material(m); AssetDatabase.CreateAsset(c, path); }
            else c.CopyPropertiesFromMaterial(m);
            c.EnableKeyword("_EMISSION");
            if (c.HasProperty("_BaseMap")) c.SetTexture("_EmissionMap", c.GetTexture("_BaseMap"));
            c.SetColor("_EmissionColor", Color.white * .9f);
            c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(c);
            return c;
        }

        // ---------------- 검사 ----------------
        static void ReportOldScripts()
        {
            int missing = 0; var other = new Dictionary<string, int>();
            foreach (var t in All())
            {
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) { missing++; continue; }
                    if (!(c is MonoBehaviour mb)) continue;
                    var ns = mb.GetType().Namespace ?? "";
                    if (ns.StartsWith("SubwayEdu") || ns.StartsWith("UnityEngine") || ns.StartsWith("Unity.") || ns.StartsWith("TMPro")) continue;
                    var k = mb.GetType().FullName;
                    other[k] = other.TryGetValue(k, out var v) ? v + 1 : 1;
                }
            }
            Log($"missing scripts {missing}");
            foreach (var kv in other) Log($"other script: {kv.Key} x{kv.Value}");
        }

        static void SetBuildScenes()
        {
            var mine = new[] { "Practice", "Chapter01_Blackout", "Chapter02_Fire" }.Select(n => SceneDir + n + ".unity").ToArray();
            var list = EditorBuildSettings.scenes.Where(s => !mine.Contains(s.path)).ToList();
            list.InsertRange(0, mine.Select(p => new EditorBuildSettingsScene(p, true)));
            EditorBuildSettings.scenes = list.ToArray();
            Log("build scenes: " + string.Join(", ", EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path))));
        }
    }
}
