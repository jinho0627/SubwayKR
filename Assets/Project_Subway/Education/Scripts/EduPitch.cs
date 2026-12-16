using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace SubwayEdu
{
    /// <summary>
    /// 오른쪽 스틱 위·아래로 시야를 천천히 위·아래로 돌린다 (좌우는 ContinuousTurnProvider).
    /// 머리 위치를 축으로 Camera Offset을 기울이며, 최대 ±maxPitch도. 오른쪽 스틱을 눌러(클릭) 수평으로 되돌린다.
    /// 텔레포트·장 전환 때도 수평으로 되돌린다.
    /// </summary>
    public class EduPitch : MonoBehaviour
    {
        public ContinuousTurnProvider turn;
        public float speed = 25f;
        public float maxPitch = 45f;
        [Range(0, 1)] public float deadZone = .5f;
        public UnityEngine.InputSystem.InputActionProperty resetButton = new UnityEngine.InputSystem.InputActionProperty(
            new UnityEngine.InputSystem.InputAction("Pitch Reset", UnityEngine.InputSystem.InputActionType.Button, "<XRController>{RightHand}/thumbstickClicked"));

        XROrigin origin;
        public float Pitch { get; private set; }

        void Awake() { origin = GetComponent<XROrigin>(); }
        void OnEnable() { resetButton.action?.Enable(); }
        void OnDisable() { resetButton.action?.Disable(); }

        void LateUpdate()
        {
            if (!origin || !turn || !origin.Camera) return;
            if (resetButton.action != null && resetButton.action.WasPressedThisFrame()) { Level(); return; }
            float y = turn.rightHandTurnInput.ReadValue().y;
            if (Mathf.Abs(y) < deadZone) return;
            // 스틱이 좌우로 더 기울었으면 회전 쪽으로 본다
            if (Mathf.Abs(turn.rightHandTurnInput.ReadValue().x) > Mathf.Abs(y)) return;
            float delta = -Mathf.Sign(y) * speed * Time.deltaTime; // 위로 밀면 위를 봄
            float target = Mathf.Clamp(Pitch + delta, -maxPitch, maxPitch);
            Apply(target - Pitch);
        }

        void Apply(float delta)
        {
            if (Mathf.Abs(delta) < 1e-4f) return;
            var cam = origin.Camera.transform;
            var off = origin.CameraFloorOffsetObject ? origin.CameraFloorOffsetObject.transform : cam.parent;
            var fwd = Vector3.ProjectOnPlane(cam.forward, origin.transform.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(cam.up, origin.transform.up);
            var right = Vector3.Cross(origin.transform.up, fwd.normalized);
            off.RotateAround(cam.position, right, delta);
            Pitch += delta;
        }

        /// <summary>시야를 수평으로 되돌린다.</summary>
        public void Level()
        {
            if (!origin || !origin.Camera) return;
            var cam = origin.Camera.transform;
            var off = origin.CameraFloorOffsetObject ? origin.CameraFloorOffsetObject.transform : cam.parent;
            var q = Quaternion.FromToRotation(off.up, origin.transform.up);
            q.ToAngleAxis(out var ang, out var axis);
            if (ang > .01f) off.RotateAround(cam.position, axis, ang);
            Pitch = 0;
        }
    }
}