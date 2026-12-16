using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SubwayVR.Scenarios
{
    /// <summary>
    /// 헤드셋 없이 PC 에서 시나리오를 확인하기 위한 임시 이동.
    /// WASD 이동 · 마우스 우클릭 드래그 시점 · C/Ctrl 자세 낮추기 · Shift 달리기.
    /// VR 리그(XR Origin)가 있으면 설치되지 않는다.
    /// </summary>
    public class DesktopFallbackController : MonoBehaviour
    {
        public float eyeHeight = 1.6f, crouchEye = .9f, speed = 1.6f, runSpeed = 3.2f, lookSpeed = .12f;
        float yaw, pitch, eye;
        float floorY;
        /// <summary>PC 테스트 이동이 켜져 있는지 (소화기·인터폰 키보드 조작용).</summary>
        public static bool Active { get; private set; }
        void OnEnable() => Active = true;
        void OnDisable() => Active = false;

        public static void InstallIfNeeded()
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (t.name.Replace(" ", "").ToLower().Contains("xrorigin")) return;
            var cam = Camera.main;
            if (!cam || cam.GetComponent<DesktopFallbackController>()) return;
            cam.gameObject.AddComponent<DesktopFallbackController>();
            Debug.Log("[SubwayVR] VR 장비가 없어 PC 테스트 이동을 켭니다 (WASD, 우클릭 시점, C 낮추기)");
        }

        void Start()
        {
            var e = transform.eulerAngles;
            yaw = e.y;
            pitch = e.x > 180 ? e.x - 360 : e.x;
            eye = eyeHeight;
            floorY = Ground(transform.position) ?? transform.position.y - eyeHeight;
        }

        float? Ground(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * .3f, Vector3.down, out var hit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return null;
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null) return;
            if (m != null && m.rightButton.isPressed)
            {
                var d = m.delta.ReadValue();
                yaw += d.x * lookSpeed;
                pitch = Mathf.Clamp(pitch - d.y * lookSpeed, -80, 80);
            }
            if (k.leftArrowKey.isPressed) yaw -= 90 * Time.deltaTime;
            if (k.rightArrowKey.isPressed) yaw += 90 * Time.deltaTime;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);

            Vector3 move = Vector3.zero;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) move += Vector3.forward;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) move += Vector3.back;
            if (k.aKey.isPressed) move += Vector3.left;
            if (k.dKey.isPressed) move += Vector3.right;
            bool crouch = k.cKey.isPressed || k.leftCtrlKey.isPressed;
            eye = Mathf.MoveTowards(eye, crouch ? crouchEye : eyeHeight, Time.deltaTime * 3);
            float v = (k.leftShiftKey.isPressed ? runSpeed : speed) * (crouch ? .55f : 1);
            var flat = Quaternion.Euler(0, yaw, 0) * move.normalized * v * Time.deltaTime;

            var next = transform.position + flat;
            // 벽 충돌 (몸통 높이에서 짧게 검사)
            var chest = new Vector3(transform.position.x, floorY + .9f, transform.position.z);
            if (flat.sqrMagnitude > 0 && Physics.SphereCast(chest, .18f, flat.normalized, out _, flat.magnitude + .05f, ~0, QueryTriggerInteraction.Ignore))
                next = transform.position;

            // 계단/턱: 위로 0.45m 이내면 올라가고, 아래로는 떨어짐
            var g = Ground(new Vector3(next.x, floorY + .45f, next.z));
            if (g.HasValue) floorY = Mathf.MoveTowards(floorY, g.Value, Time.deltaTime * (g.Value < floorY ? 6 : 4));
            else floorY -= 9.8f * Time.deltaTime * .5f;
            next.y = floorY + eye;
            transform.position = next;
#endif
        }
    }
}
