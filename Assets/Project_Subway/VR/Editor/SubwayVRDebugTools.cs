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
}
