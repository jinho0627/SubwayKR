using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SubwayEdu
{
    /// <summary>
    /// 자세: 오른쪽 A = 점프 (시야가 위로 올랐다 내려옴), 오른쪽 B = 앉기/일어서기 전환 (시야 높이가 crouchDrop만큼 낮아짐).
    /// Camera Offset을 위아래로만 옮긴다(손도 함께 내려감). 바닥 충돌·이동은 그대로라 끼이지 않는다.
    /// 화재 챕터에서는 앉은 자세로 연기 아래를 지나가는 연습을 할 수 있다.
    /// </summary>
    public class EduPosture : MonoBehaviour
    {
        public InputActionProperty jumpButton = new InputActionProperty(new InputAction("Jump", InputActionType.Button, "<XRController>{RightHand}/primaryButton"));
        public InputActionProperty crouchButton = new InputActionProperty(new InputAction("Crouch", InputActionType.Button, "<XRController>{RightHand}/secondaryButton"));
        public float jumpHeight = .45f;
        public float jumpTime = .6f;
        public float crouchDrop = .6f;

        public bool Crouching { get; private set; }
        public bool Jumping => jumpT < jumpTime;

        XROrigin origin;
        float crouchNow, applied, jumpT = 99;

        void Awake() { origin = GetComponent<XROrigin>(); }
        void OnEnable() { jumpButton.action?.Enable(); crouchButton.action?.Enable(); }
        void OnDisable() { jumpButton.action?.Disable(); crouchButton.action?.Disable(); }

        public void Jump() { if (!Jumping) { jumpT = 0; if (Crouching) Crouching = false; } }
        public void ToggleCrouch() { Crouching = !Crouching; EduGuide.Toast(Crouching ? "낮은 자세 (B: 일어서기)" : "일어섰습니다", 1.5f); }

        void Update()
        {
            if (jumpButton.action != null && jumpButton.action.WasPressedThisFrame()) Jump();
            if (crouchButton.action != null && crouchButton.action.WasPressedThisFrame()) ToggleCrouch();
            crouchNow = Mathf.MoveTowards(crouchNow, Crouching ? -crouchDrop : 0, Time.deltaTime * 2.2f);
            float jump = 0;
            if (jumpT < jumpTime) { jumpT += Time.deltaTime; float t = Mathf.Clamp01(jumpT / jumpTime); jump = 4 * jumpHeight * t * (1 - t); }
            float want = crouchNow + jump;
            if (!origin || Mathf.Abs(want - applied) < 1e-5f) return;
            var off = origin.CameraFloorOffsetObject ? origin.CameraFloorOffsetObject.transform : origin.Camera.transform.parent;
            off.position += origin.transform.up * (want - applied); // 상대 이동: 시야 기울기(EduPitch)와 함께 써도 됨
            applied = want;
        }
    }
}