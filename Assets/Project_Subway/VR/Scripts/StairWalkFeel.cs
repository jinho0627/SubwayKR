using Unity.XR.CoreUtils;
using UnityEngine;

namespace SubwayVR
{
    /// <summary>
    /// 계단 위를 걸을 때 실제로 한 칸씩 딛는 느낌을 준다.
    /// 계단에는 디딤판 모서리를 잇는 보이지 않는 경사면(이 오브젝트의 BoxCollider)이 있어서 높이가 끊기지 않고 자연스럽게 오르내리고,
    /// 수평으로 한 칸(run)만큼 움직일 때마다 머리가 살짝 내려갔다 올라오는 흔들림을 더한다.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class StairWalkFeel : MonoBehaviour
    {
        [Tooltip("디딤판 한 칸의 깊이 (m)")]
        public float stepRun = .314f;
        [Tooltip("한 걸음마다 머리가 내려가는 정도 (m). 멀미가 나면 0으로")]
        public float bobAmount = .022f;
        [Tooltip("계단 영역 (월드). 이 안에서만 흔들림 적용")]
        public Bounds area;

        XROrigin origin;
        Transform offsetObj;
        float phase, applied;
        Vector3 lastPos;

        void Start()
        {
            origin = FindFirstObjectByType<XROrigin>();
            if (origin)
            {
                offsetObj = origin.CameraFloorOffsetObject ? origin.CameraFloorOffsetObject.transform : null;
                lastPos = Feet();
            }
        }

        // XR Origin 원점이 아니라 실제 머리 아래 발 위치 기준 (방 안에서 걸어 다닌 만큼 원점과 어긋나므로)
        Vector3 Feet()
        {
            var cam = origin.Camera ? origin.Camera.transform.position : origin.transform.position;
            return new Vector3(cam.x, origin.transform.position.y, cam.z);
        }

        void LateUpdate()
        {
            if (!origin || !offsetObj) return;
            var pos = Feet();
            var delta = pos - lastPos;
            lastPos = pos;
            bool onStair = area.Contains(pos + Vector3.up * .1f);
            float horizontal = new Vector2(delta.x, delta.z).magnitude;
            float target = 0;
            if (onStair && horizontal > 1e-4f && horizontal < .5f)
            {
                phase += horizontal / stepRun;
                target = -bobAmount * (.5f - .5f * Mathf.Cos(phase * Mathf.PI * 2f));
            }
            else
            {
                phase = 0;
            }
            float smoothed = Mathf.Lerp(applied, target, 1 - Mathf.Exp(-20f * Time.deltaTime));
            var lp = offsetObj.localPosition;
            lp.y += smoothed - applied;
            offsetObj.localPosition = lp;
            applied = smoothed;
        }
    }
}
