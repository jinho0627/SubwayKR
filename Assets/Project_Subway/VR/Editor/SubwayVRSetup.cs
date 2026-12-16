using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SubwayVR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using Object = UnityEngine.Object;

/// <summary>
/// Subway_Environment_Revision 씬을 복사해 Escape_Basic 씬을 만들고 VR 기본 탈출 흐름을 연결한다.
/// 원본 씬과 프리팹은 건드리지 않는다. 다시 실행하면 Escape_Basic을 원본에서 새로 만든다.
/// </summary>
public static class SubwayVRSetup
{
    const string Source = "Assets/Project_Subway/Scenes/Subway_Environment_Revision.unity";
    public const string Target = "Assets/Project_Subway/Scenes/Escape_Basic.unity";
    const string Generated = "Assets/Project_Subway/VR/Generated/";
    const string RigPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string SimulatorPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/XR Interaction Simulator/XR Interaction Simulator.prefab";
    static readonly float[] Stops = { -4.727f, 2.543f, 9.8376f };
    static readonly StringBuilder report = new StringBuilder();

    [MenuItem("Tools/SubwayVR/탈출 흐름 셋업 (Escape_Basic 씬 다시 만들기)")]
    static void Menu()
    {
        if (!EditorUtility.DisplayDialog("SubwayVR", "Subway_Environment_Revision 씬을 복사해 Escape_Basic 씬을 새로 만들고 VR 상호작용을 연결합니다.\nEscape_Basic을 직접 수정했다면 그 내용은 덮어써집니다.", "만들기", "취소")) return;
        Debug.Log(Build());
    }

    public static string Build()
    {
        report.Clear();
        var active = SceneManager.GetActiveScene();
        if (active.isDirty && active.path != Target) return "현재 씬에 저장 안 된 변경이 있습니다: " + active.path;
        Directory.CreateDirectory(Generated);
        if (File.Exists(Target)) AssetDatabase.DeleteAsset(Target);
        AssetDatabase.CopyAsset(Source, Target);
        var scene = EditorSceneManager.OpenScene(Target);

        var root = new GameObject("VR Escape").transform;
        new GameObject("XR Interaction Manager", typeof(XRInteractionManager)).transform.SetParent(root);

        var trainDoors = BuildTrainDoors(root);
        var screenDoors = BuildScreenDoors(root);
        var devices = BuildDevices(trainDoors);
        var (panel, lamps) = BuildLampCabinet();
        var platformUnlocks = BuildTeleport(root);
        BuildBlockers(root);

        var platformZone = Zone(root, "Zone_Platform", new Vector3(18f, 1.2f, 2.5f), new Vector3(5.2f, 2.6f, 23.8f));
        var exitZone = Zone(root, "Zone_ExitTop", new Vector3(28.2f, 3.9f, 2.54f), new Vector3(2.6f, 2.2f, 3.4f));
        var guide = new GameObject("ExitGuideTarget").transform;
        guide.SetParent(root);
        guide.position = new Vector3(21.3f, 2.2f, 2.54f);

        var mgr = new GameObject("EscapeFlowManager").AddComponent<EscapeFlowManager>();
        mgr.transform.SetParent(root);
        mgr.devices = devices;
        mgr.screenDoors = screenDoors;
        mgr.platformZone = platformZone;
        mgr.lampCabinetPanel = panel;
        mgr.lamps = lamps;
        mgr.exitZone = exitZone;
        mgr.exitGuideTarget = guide;
        var unlocker = mgr.gameObject.AddComponent<StepUnlocker>();
        unlocker.manager = mgr;
        unlocker.step = EscapeFlowManager.Step.ExitToPlatform;
        unlocker.targets = platformUnlocks;

        BuildRig(root);
        ConfigureSimulator(false);
        ConfigureQuest();
        ConfigureOpenXR();
        AddToBuildSettings();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        report.AppendLine("saved " + Target);
        File.WriteAllText("Temp/ClaudeBridge/setup.txt", report.ToString());
        return report.ToString();
    }

    // ---------- 공통 ----------
    static IEnumerable<Transform> All() => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true));
    static void Log(string s) => report.AppendLine(s);

    static void ClearStatic(GameObject g)
    {
        foreach (var t in g.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
    }

    static EscapeZone Zone(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var g = new GameObject(name, typeof(BoxCollider));
        g.transform.SetParent(parent);
        g.transform.position = center;
        var b = g.GetComponent<BoxCollider>();
        b.size = size;
        b.isTrigger = true;
        return g.AddComponent<EscapeZone>();
    }

    // ---------- 열차 출입문: 한 덩어리 메시를 좌우 문짝으로 나눔 ----------
    static List<SlidingDoor> BuildTrainDoors(Transform root)
    {
        var result = new List<SlidingDoor>();
        var doorRoot = new GameObject("TrainDoors").transform;
        doorRoot.SetParent(root);
        var renderers = All().Select(t => t.GetComponent<MeshRenderer>()).Where(r => r).ToArray();
        for (int i = 0; i < Stops.Length; i++)
        {
            float z = Stops[i];
            var parts = renderers.Where(r => (r.name == "polySurface1240" || r.name == "Door_Window") && Mathf.Abs(r.bounds.center.z - z) < .1f && r.bounds.center.x > 14.5f).ToArray();
            var group = new GameObject("TrainDoor_" + (i + 1)).transform;
            group.SetParent(doorRoot);
            var left = new GameObject("Leaf_Left").transform;
            var right = new GameObject("Leaf_Right").transform;
            left.SetParent(group); right.SetParent(group);
            float center = z;
            foreach (var r in parts)
            {
                var mf = r.GetComponent<MeshFilter>();
                for (int side = 0; side < 2; side++)
                {
                    var mesh = SplitMesh(mf.sharedMesh, r.transform, center, side == 0, $"TrainDoor{i + 1}_{r.name}_{(side == 0 ? "L" : "R")}");
                    var g = new GameObject(r.name);
                    g.transform.SetParent(side == 0 ? left : right);
                    g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    g.transform.localScale = r.transform.lossyScale;
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    g.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                    if (r.name == "polySurface1240") g.AddComponent<BoxCollider>();
                }
                r.gameObject.SetActive(false);
            }
            Log($"TrainDoor {i + 1}: split {parts.Length} meshes");
            // 손으로 미는 영역 (문 틈 앞, 객실 쪽)
            var zoneGo = new GameObject("GrabZone", typeof(BoxCollider));
            zoneGo.transform.SetParent(group);
            zoneGo.transform.position = new Vector3(14.74f, 1.1f, z);
            zoneGo.GetComponent<BoxCollider>().size = new Vector3(.06f, 1.6f, .5f);
            var door = zoneGo.AddComponent<SlidingDoor>();
            door.slideAxis = Vector3.forward;
            door.travel = .66f;
            door.leaves.Add(new SlidingDoor.Leaf { transform = left, openOffset = new Vector3(0, 0, -.66f) });
            door.leaves.Add(new SlidingDoor.Leaf { transform = right, openOffset = new Vector3(0, 0, .66f) });
            result.Add(door);
        }
        return result;
    }

    static Mesh SplitMesh(Mesh src, Transform tf, float centerZ, bool lower, string name)
    {
        var v = src.vertices; var n = src.normals; var tg = src.tangents; var uv = src.uv; var uv2 = src.uv2; var col = src.colors;
        var map = new Dictionary<int, int>();
        var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nuv = new List<Vector2>(); var nuv2 = new List<Vector2>(); var nc = new List<Color>();
        var subs = new List<List<int>>();
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var tris = src.GetTriangles(s);
            var outTris = new List<int>();
            for (int k = 0; k < tris.Length; k += 3)
            {
                var c = tf.TransformPoint((v[tris[k]] + v[tris[k + 1]] + v[tris[k + 2]]) / 3f);
                if ((c.z < centerZ) != lower) continue;
                for (int j = 0; j < 3; j++)
                {
                    int idx = tris[k + j];
                    if (!map.TryGetValue(idx, out int ni))
                    {
                        ni = nv.Count; map[idx] = ni;
                        nv.Add(v[idx]);
                        if (n.Length > 0) nn.Add(n[idx]);
                        if (tg.Length > 0) nt.Add(tg[idx]);
                        if (uv.Length > 0) nuv.Add(uv[idx]);
                        if (uv2.Length > 0) nuv2.Add(uv2[idx]);
                        if (col.Length > 0) nc.Add(col[idx]);
                    }
                    outTris.Add(ni);
                }
            }
            subs.Add(outTris);
        }
        var m = new Mesh { name = name, indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(nv);
        if (nn.Count > 0) m.SetNormals(nn);
        if (nt.Count > 0) m.SetTangents(nt);
        if (nuv.Count > 0) m.SetUVs(0, nuv);
        if (nuv2.Count > 0) m.SetUVs(1, nuv2);
        if (nc.Count > 0) m.SetColors(nc);
        m.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s);
        m.RecalculateBounds();
        string path = Generated + name.Replace(" ", "_") + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------- 스크린도어 ----------
    static List<SlidingDoor> BuildScreenDoors(Transform root)
    {
        var result = new List<SlidingDoor>();
        var psds = All().Where(t => t.name == "PlatformScreenDoors" && t.parent && t.parent.name == "Platform").OrderBy(t => t.position.z).ToArray();
        for (int i = 0; i < psds.Length; i++)
        {
            var p = psds[i];
            var left = p.Find("DoorLeft");
            var right = p.Find("DoorRight");
            ClearStatic(p.gameObject);
            foreach (var leaf in new[] { left, right })
            {
                var glass = leaf.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                var box = leaf.gameObject.AddComponent<BoxCollider>();
                box.center = leaf.InverseTransformPoint(glass.center);
                var size = leaf.InverseTransformVector(glass.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Max(.05f, Mathf.Abs(size.z)));
            }
            var zoneGo = new GameObject("PSD_GrabZone_" + (i + 1), typeof(BoxCollider));
            zoneGo.transform.SetParent(root);
            zoneGo.transform.position = new Vector3(15.06f, 1.1f, p.position.z);
            zoneGo.GetComponent<BoxCollider>().size = new Vector3(.05f, 1.6f, .5f);
            var door = zoneGo.AddComponent<SlidingDoor>();
            door.slideAxis = Vector3.forward;
            door.travel = .86f;
            float dl = Mathf.Sign(left.position.z - p.position.z), dr = Mathf.Sign(right.position.z - p.position.z);
            door.leaves.Add(new SlidingDoor.Leaf { transform = left, openOffset = new Vector3(0, 0, dl * .86f) });
            door.leaves.Add(new SlidingDoor.Leaf { transform = right, openOffset = new Vector3(0, 0, dr * .86f) });
            result.Add(door);
            Log($"PSD {i + 1} at z={p.position.z:F3}");
        }
        return result;
    }

    // ---------- 비상개방장치 ----------
    static PivotGrabInteractable Pivot(Transform t, Vector3 axis, float min, float max, float complete, bool lockDone, float snap)
    {
        var p = t.gameObject.AddComponent<PivotGrabInteractable>();
        p.localAxis = axis;
        p.minAngle = min;
        p.maxAngle = max;
        p.completeAngle = complete;
        p.lockWhenComplete = lockDone;
        p.snapAngleOnComplete = snap;
        p.selectMode = InteractableSelectMode.Single;
        return p;
    }

    static List<EmergencyDoorDevice> BuildDevices(List<SlidingDoor> trainDoors)
    {
        var list = new List<EmergencyDoorDevice>();
        foreach (var t in All().Where(t => t.name == "SeatCock" || t.name == "EmergencyDial").ToArray())
        {
            ClearStatic(t.gameObject);
            bool lower = t.name == "SeatCock";
            int idx = Enumerable.Range(0, Stops.Length).OrderBy(k => Mathf.Abs(Stops[k] - t.position.z)).First();
            var dev = t.gameObject.AddComponent<EmergencyDoorDevice>();
            dev.kind = lower ? EmergencyDoorDevice.Kind.LowerCock : EmergencyDoorDevice.Kind.UpperHandle;
            dev.doorIndex = idx;
            dev.trainDoor = trainDoors[idx];
            dev.cover = Pivot(t.Find(lower ? "HingePivot" : "CoverPivot"), Vector3.right, 0, 110, 60, false, float.NaN);
            dev.handle = Pivot(t.Find(lower ? "LeverPivot" : "HandlePivot"), Vector3.forward, -90, 90, 75, true, float.NaN);
            list.Add(dev);
            Log($"{t.name} -> door {idx + 1}");
        }
        return list.OrderBy(d => d.doorIndex).ThenBy(d => d.kind).ToList();
    }

    // ---------- 비상조명등함 ----------
    static (PivotGrabInteractable, List<EmergencyLamp>) BuildLampCabinet()
    {
        var cab = All().First(t => t.name == "EmergencyLightCabinet");
        ClearStatic(cab.gameObject);
        var panel = Pivot(cab.Find("PanelPivot"), Vector3.right, 0, 115, 65, false, float.NaN);
        var lamps = new List<EmergencyLamp>();
        foreach (var lampT in cab.Cast<Transform>().Where(t => t.name.StartsWith("Lamp_")).ToArray())
        {
            var body = lampT.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = .6f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = lampT.gameObject.AddComponent<XRGrabInteractable>();
            grab.attachTransform = lampT.Find("GripAnchor");
            grab.useDynamicAttach = false;
            grab.throwOnDetach = false;
            var lightGo = new GameObject("Beam", typeof(Light));
            lightGo.transform.SetParent(lampT, false);
            lightGo.transform.localPosition = new Vector3(0, .26f, 0);
            lightGo.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Spot;
            light.range = 14;
            light.spotAngle = 42;
            light.intensity = 25;
            light.color = new Color(1f, .96f, .85f);
            light.shadows = LightShadows.None;
            var lamp = lampT.gameObject.AddComponent<EmergencyLamp>();
            lamp.cabinetPanel = panel;
            lamp.beam = light;
            var lens = lampT.Find("Lens");
            lamp.lens = lens ? lens.GetComponent<Renderer>() : null;
            lamp.switchButton = lampT.Find("Switch");
            lamps.Add(lamp);
        }
        Log("Lamps " + lamps.Count);
        return (panel, lamps);
    }

    // ---------- 이동: 텔레포트 영역 ----------
    static List<Behaviour> BuildTeleport(Transform root)
    {
        var platform = new List<Behaviour>();
        foreach (var t in All().ToArray())
        {
            var col = t.GetComponent<Collider>();
            if (!col) continue;
            bool train = t.name.StartsWith("Train_Floor");
            // 계단 디딤판은 경사면(StairRamp)이 대신 받으므로 텔레포트 대상에서 뺌
            bool station = t.name == "Granite tiles" || t.name == "Upper landing" || t.name == "Apron";
            if (!train && !station) continue;
            var area = t.gameObject.AddComponent<TeleportationArea>();
            area.colliders.Clear();
            area.colliders.Add(col);
            if (station) { area.enabled = false; platform.Add(area); }
        }
        // 열차와 승강장 사이 틈을 덮는 발판 (출입문 위치)
        foreach (float z in Stops)
        {
            var g = new GameObject("DoorGapStep", typeof(BoxCollider));
            g.transform.SetParent(root);
            g.transform.position = new Vector3(14.9f, -.05f, z);
            g.GetComponent<BoxCollider>().size = new Vector3(.24f, .11f, 1.4f);
        }
        platform.Add(BuildStairRamp(root));
        Log("Teleport areas: platform/stair " + platform.Count);
        return platform;
    }

    // ---------- 계단: 디딤판 모서리를 잇는 보이지 않는 경사면 ----------
    static Behaviour BuildStairRamp(Transform root)
    {
        // HanseongStructure.Stairs 와 같은 치수: 계단 그룹 원점 (20.8, F, 2.543), 로컬 +Z = 월드 +X
        const float rise = .162f, run = .314f, start = .365f, F = .0058f, wallX = 20.8f, centerZ = 2.543f;
        const int count = 18;
        float x0 = wallX + start - run, y0 = F;                       // 경사선이 바닥과 만나는 점
        float x1 = wallX + start + (count - 1) * run, y1 = F + rise * count; // 마지막 디딤판 모서리
        var a = new Vector3(x0, y0, centerZ);
        var b = new Vector3(x1, y1, centerZ);
        float angle = Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg;
        var rot = Quaternion.Euler(0, 0, angle);
        const float thick = .1f;
        var g = new GameObject("StairRamp", typeof(BoxCollider));
        g.transform.SetParent(root);
        g.transform.SetPositionAndRotation((a + b) / 2 - rot * Vector3.up * (thick / 2), rot);
        g.GetComponent<BoxCollider>().size = new Vector3(Vector3.Distance(a, b) + .02f, thick, 3.2f);
        var feel = g.AddComponent<StairWalkFeel>();
        feel.stepRun = run;
        feel.area = new Bounds(new Vector3((x0 + x1) / 2 + .2f, (y0 + y1) / 2, centerZ), new Vector3(x1 - x0 + .6f, y1 - y0 + 2.5f, 3.4f));
        var area = g.AddComponent<TeleportationArea>();
        area.colliders.Clear();
        area.colliders.Add(g.GetComponent<BoxCollider>());
        area.enabled = false;
        Log($"Stair ramp {angle:F1} deg");
        return area;
    }

    // ---------- 승강장 쪽 막힘(스크린도어 고정부) ----------
    static void BuildBlockers(Transform root)
    {
        var parent = new GameObject("Blockers").transform;
        parent.SetParent(root);
        float zMin = -9.45f, zMax = 14.55f;
        var edges = new List<float> { zMin };
        foreach (float z in Stops) { edges.Add(z - .88f); edges.Add(z + .88f); }
        edges.Add(zMax);
        for (int k = 0; k < edges.Count; k += 2)
        {
            float a = edges[k], b = edges[k + 1];
            var g = new GameObject("PSD_FixedWall", typeof(BoxCollider));
            g.transform.SetParent(parent);
            g.transform.position = new Vector3(15.16f, 1.2f, (a + b) / 2);
            g.GetComponent<BoxCollider>().size = new Vector3(.1f, 2.4f, b - a);
        }
    }

    // ---------- XR Rig ----------
    static void BuildRig(Transform root)
    {
        var oldCam = All().FirstOrDefault(t => t.name == "Main Camera" && t.parent == null);
        if (oldCam) oldCam.gameObject.SetActive(false);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab);
        if (!prefab) { Log("XR Rig prefab missing: " + RigPrefab); return; }
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        rig.transform.SetPositionAndRotation(new Vector3(13.3f, .006f, 5.0f), Quaternion.Euler(0, 135, 0));
        // Quest에서 바닥 기준 추적(Floor): 실제 키만큼 머리 높이가 잡힘. 지정 안 하면 런타임에 따라 머리가 바닥에 붙는 경우가 있음
        var xrOrigin = rig.GetComponent<Unity.XR.CoreUtils.XROrigin>();
        xrOrigin.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Floor;
        xrOrigin.CameraYOffset = 1.36144f; // Device 모드로 떨어질 때만 쓰이는 눈높이
        PrefabUtility.RecordPrefabInstancePropertyModifications(xrOrigin);
        Log("XR Rig placed (tracking origin: Floor)");
    }

    public static string SimulatorOn() => ConfigureSimulator(true);
    public static string SimulatorOff() => ConfigureSimulator(false);

    [MenuItem("Tools/SubwayVR/XR 시뮬레이터 켜기 (헤드셋 없이 테스트)")]
    static void MenuSimOn() => Debug.Log(ConfigureSimulator(true));

    [MenuItem("Tools/SubwayVR/XR 시뮬레이터 끄기 (Quest로만 테스트)")]
    static void MenuSimOff() => Debug.Log(ConfigureSimulator(false));

    /// <summary>
    /// Quest 실기기(Link 또는 APK) 기준 설정. 시뮬레이터가 켜져 있으면 실제 컨트롤러 입력과 겹치므로 기본은 끔.
    /// </summary>
    [MenuItem("Tools/SubwayVR/Quest 빌드 설정 적용")]
    public static string ConfigureQuest()
    {
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        ConfigureOpenXR();
        AssetDatabase.SaveAssets();
        Log("Quest: minSdk 32, ARM64, IL2CPP, LandscapeLeft");
        return report.ToString();
    }

    public static string ConfigureSimulator(bool on)
    {
        try
        {
            var type = typeof(XRInteractionManager).Assembly.GetType("UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulatorSettings");
            var inst = type.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy).GetValue(null) as Object;
            var so = new SerializedObject(inst);
            so.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab").boolValue = on;
            so.FindProperty("m_AutomaticallyInstantiateInEditorOnly").boolValue = true;
            so.FindProperty("m_UseClassic").boolValue = false;
            so.FindProperty("m_SimulatorPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefab);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(inst);
            Log("Simulator " + (on ? "ON" : "OFF") + ": " + AssetDatabase.GetAssetPath(inst));
        }
        catch (Exception e) { Log("Simulator setup failed: " + e.Message); }
        AssetDatabase.SaveAssets();
        return report.ToString();
    }

    static void ConfigureOpenXR()
    {
        try
        {
            var getOrCreate = typeof(XRGeneralSettingsPerBuildTarget).GetMethod("GetOrCreate", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var per = (XRGeneralSettingsPerBuildTarget)getOrCreate.Invoke(null, null);
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                if (!per.HasSettingsForBuildTarget(group)) per.CreateDefaultSettingsForBuildTarget(group);
                if (!per.HasManagerSettingsForBuildTarget(group)) per.CreateDefaultManagerSettingsForBuildTarget(group);
                var general = per.SettingsForBuildTarget(group);
                general.InitManagerOnStart = true;
                bool ok = XRPackageMetadataStore.AssignLoader(per.ManagerSettingsForBuildTarget(group), "UnityEngine.XR.OpenXR.OpenXRLoader", group);
                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (settings)
                {
                    foreach (var f in settings.GetFeatures())
                    {
                        if (f is OculusTouchControllerProfile || f is MetaQuestTouchPlusControllerProfile || f is MetaQuestTouchProControllerProfile) f.enabled = true;
                        if (group == BuildTargetGroup.Android && f is MetaQuestFeature) f.enabled = true;
                    }
                    EditorUtility.SetDirty(settings);
                }
                Log($"OpenXR {group}: loader={ok} settings={(settings != null)}");
            }
        }
        catch (Exception e) { Log("OpenXR setup failed: " + e); }
    }

    static void AddToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == Target);
        scenes.Insert(0, new EditorBuildSettingsScene(Target, true));
        foreach (var s in scenes.Where(s => s.path == "Assets/Scenes/SampleScene.unity")) s.enabled = false;
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
