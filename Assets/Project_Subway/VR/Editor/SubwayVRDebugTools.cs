using System.Linq;
using SubwayVR;
using UnityEditor;
using UnityEngine;

/// <summary>플레이 모드에서 탈출 흐름을 메뉴로 한 단계씩 진행해 보는 디버그 도구.</summary>
static class SubwayVRDebugTools
{
    static EscapeFlowManager M => Object.FindFirstObjectByType<EscapeFlowManager>();

    [MenuItem("Tools/SubwayVR/플레이 중: 다음 단계로 강제 진행 %#n")]
    public static string Skip()
    {
        var m = M;
        if (!m) return "no manager (play mode?)";
        var before = m.Current;
        m.DebugSkip();
        return before + " -> " + m.Current;
    }

    public static string Status()
    {
        var m = M;
        if (!m) return "no manager";
        var cam = Camera.main;
        return $"step={m.Current} t={m.ElapsedTime:0.0} cam={(cam ? cam.transform.position.ToString("F2") : "none")} doors={string.Join(",", Object.FindObjectsByType<SlidingDoor>(FindObjectsSortMode.None).Select(d => d.name + ":" + d.Openness.ToString("F2")))}";
    }

    /// <summary>카메라(XR Origin)를 다음 목표 근처로 옮긴다 (영상 캡처/확인용).</summary>
    public static string MoveRig(Vector3 pos, float yaw)
    {
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (!origin) return "no origin";
        var cc = origin.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        // 카메라(머리)가 목표 지점 위에 오도록 원점을 옮김 (시뮬레이터의 머리 위치 오프셋 보정)
        float h = origin.CameraInOriginSpaceHeight;
        origin.MoveCameraToWorldLocation(pos + Vector3.up * h);
        if (cc) cc.enabled = true;
        return "moved";
    }

    public static string ToPlatform() => MoveRig(new Vector3(17.5f, .006f, 4.2f), 90);
    public static string ToExitTop() => MoveRig(new Vector3(28.0f, 2.95f, 2.54f), 90);
    public static string ToDoor2() => MoveRig(new Vector3(13.9f, .006f, 3.9f), 135);

    /// <summary>실제 XR 상호작용 경로로 조명등 3개를 차례로 잡고(그립) 트리거로 켜 본다.</summary>
    public static string TestAllLamps()
    {
        var sb = new System.Text.StringBuilder();
        var mgr = Object.FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
        var hands = Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(FindObjectsSortMode.None);
        if (!mgr || hands.Length == 0) return "no manager/interactor";
        var hand = hands[0];
        foreach (var lamp in Object.FindObjectsByType<EmergencyLamp>(FindObjectsSortMode.None).OrderBy(l => l.name))
        {
            var grab = lamp.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            bool selectable = grab.enabled && grab.IsSelectableBy((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand);
            if (selectable) mgr.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand, grab);
            var args = new UnityEngine.XR.Interaction.Toolkit.ActivateEventArgs { interactorObject = hand, interactableObject = grab };
            ((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRActivateInteractable)grab).OnActivated(args);
            sb.Append($"{lamp.name}: selectable={selectable} held={grab.isSelected} on={lamp.IsOn} light={(lamp.beam && lamp.beam.enabled)} | ");
            if (grab.isSelected) mgr.SelectExit((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand, grab);
        }
        return sb.ToString();
    }

    // ---------- 계단 걷기 시험: 캐릭터 컨트롤러를 일정 속도로 움직이며 머리 높이를 기록 ----------
    static float walkDir, walkUntil, vy;
    static readonly System.Text.StringBuilder walkLog = new System.Text.StringBuilder();
    public static string WalkUp() => Walk(1);
    public static string WalkDown() => Walk(-1);
    public static string StairBottom() => MoveRig(new Vector3(20.3f, .006f, 2.54f), 90);
    public static string StairTop() => MoveRig(new Vector3(27.6f, 2.95f, 2.54f), 90);
    static string Walk(float dir)
    {
        walkDir = dir; walkUntil = Time.time + 8f; vy = 0; walkLog.Clear();
        EditorApplication.update -= WalkTick; EditorApplication.update += WalkTick;
        return "walking";
    }
    static float lastLog;
    static void WalkTick()
    {
        var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (!Application.isPlaying || !origin || Time.time > walkUntil)
        {
            EditorApplication.update -= WalkTick;
            System.IO.File.WriteAllText("Temp/ClaudeBridge/walk.txt", walkLog.ToString());
            return;
        }
        var cc = origin.GetComponent<CharacterController>();
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        vy = cc.isGrounded ? -1f : vy - 9.81f * dt;
        cc.Move(new Vector3(walkDir * 1.0f * dt, vy * dt, 0));
        if (Time.time - lastLog > .15f)
        {
            lastLog = Time.time;
            var ct = origin.Camera.transform.position; walkLog.AppendLine($"headX={ct.x:F2} feetY={origin.transform.position.y:F3} eye={ct.y - origin.transform.position.y:F3} grounded={cc.isGrounded}");
        }
    }
}
