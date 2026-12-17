using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace SubwayEdu
{
    /// <summary>
    /// 오른쪽 스틱 = 자유 시야. 좌우(회전)·위아래를 기울인 만큼 부드럽게 천천히 가감속하며 돌린다.
    /// 물건을 들고 있을 때는 시야 대신 든 물건을 돌린다 (문·덮개 같은 고정 장치를 잡고 있으면 아무것도 돌리지 않음).
    /// 좌우는 제한 없음, 위아래는 뒤집히지 않도록 ±maxPitch(거의 수직)까지. 스틱을 누르면(클릭) 위아래를 수평으로 되돌린다.
    /// ContinuousTurnProvider는 입력만 빌려 쓰고 꺼 둔다. 텔레포트 때도 수평으로 되돌린다.
    /// </summary>
    public class EduPitch : MonoBehaviour
    {
        public ContinuousTurnProvider turn;
        [Tooltip("좌우 최대 속도 (도/초)")] public float yawSpeed = 60f;
        [Tooltip("위아래 최대 속도 (도/초)")] public float speed = 45f;
        public float maxPitch = 85f;
        [Range(0, 1)] public float deadZone = .12f;
        [Tooltip("가감속 정도 (클수록 빠르게 반응)")] public float smoothing = 4f;
        [Tooltip("물건을 들고 있을 때 스틱으로 물건을 돌리는 속도 (도/초)")] public float objectRotateSpeed = 90f;
        public InputActionProperty resetButton = new InputActionProperty(
            new InputAction("Pitch Reset", InputActionType.Button, "<XRController>{RightHand}/thumbstickClicked"));

        [Tooltip("오른쪽 스틱 원시 입력. XRI 기본 Turn 동작은 위쪽(텔레포트용)을 걸러내므로 따로 읽는다")]
        public InputActionProperty stick = new InputActionProperty(
            new InputAction("View Stick", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}") { expectedControlType = "Vector2" });

        XROrigin origin;
        Vector2 smooth;
        public float Pitch { get; private set; }

        void Awake() { origin = GetComponent<XROrigin>(); }
        void OnEnable() { resetButton.action?.Enable(); stick.action?.Enable(); if (turn) turn.enabled = false; }
        void OnDisable() { resetButton.action?.Disable(); stick.action?.Disable(); }

        static float Shape(float v, float dz) => Mathf.Abs(v) < dz ? 0 : Mathf.Sign(v) * Mathf.Pow(Mathf.InverseLerp(dz, 1, Mathf.Abs(v)), 2f);

        void LateUpdate()
        {
            if (!origin || !turn || !origin.Camera) return;
            if (resetButton.action != null && resetButton.action.WasPressedThisFrame()) Level();
            // 시험 코드가 Turn 입력에 직접 값을 넣은 경우만 그 값을 쓰고, 평소에는 스틱 원시 값(상하좌우 모두)을 쓴다
            var v = turn.rightHandTurnInput.inputSourceMode == UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputValueReader.InputSourceMode.ManualValue
                ? turn.rightHandTurnInput.ReadValue()
                : (stick.action != null ? stick.action.ReadValue<Vector2>() : Vector2.zero);
            var raw = new Vector2(Shape(v.x, deadZone), Shape(v.y, deadZone));
            smooth = Vector2.Lerp(smooth, raw, 1 - Mathf.Exp(-smoothing * Time.deltaTime));
            if (smooth.sqrMagnitude < 1e-6f) return;
            var cam = origin.Camera.transform;
            // 물건을 들고 있으면 시야는 그대로 두고 든 물건만 돌린다 (오른손 우선)
            var holder = Holding(EduHand.Right) ? EduHand.Right : Holding(EduHand.Left) ? EduHand.Left : null;
            if (holder)
            {
                var held = holder.Held as UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable;
                if (held)
                {
                    var at = holder.interactor.GetAttachTransform(held);
                    at.Rotate(origin.transform.up, -smooth.x * objectRotateSpeed * Time.deltaTime, Space.World);
                    at.Rotate(cam.right, smooth.y * objectRotateSpeed * Time.deltaTime, Space.World);
                }
                return;
            }
            // 좌우: 머리 위치를 축으로 몸 전체 회전
            origin.transform.RotateAround(cam.position, origin.transform.up, smooth.x * yawSpeed * Time.deltaTime);
            // 위아래
            float target = Mathf.Clamp(Pitch - smooth.y * speed * Time.deltaTime, -maxPitch, maxPitch);
            Apply(target - Pitch);
        }

        static bool Holding(EduHand h) => h && h.IsHolding;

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