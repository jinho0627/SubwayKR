using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace SubwayEdu
{
    /// <summary>
    /// 연습 씬 전용 지정 지점 텔레포트 (9장 Teleportation Anchor + Teleportation Provider).
    /// 왼쪽 X 버튼을 누르고 있는 동안 왼손에서 포물선을 보여주고, 놓을 때 빛나는 바닥 표식(Anchor)을 가리키고 있으면 그곳으로 이동한다.
    /// 조준 중에는 스틱 이동과 새 물건 선택을 잠시 막는다. 고정 장치를 잡고 있으면 시작하지 않는다.
    /// 챕터 1·2에서는 이 컴포넌트를 끈다(enabled = false).
    /// </summary>
    public class EduTeleport : MonoBehaviour
    {
        public XRRayInteractor teleportRay;
        public TeleportationProvider provider;
        public Behaviour moveProvider;
        public InputActionProperty aimButton = new InputActionProperty(new InputAction("Teleport Aim", InputActionType.Button, "<XRController>{LeftHand}/primaryButton"));

        public bool Aiming { get; private set; }
        public int TeleportCount { get; private set; }
        public System.Action onTeleported;

        void OnEnable()
        {
            if (aimButton.action != null) aimButton.action.Enable();
            if (teleportRay) teleportRay.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (aimButton.action != null) aimButton.action.Disable();
            EndAim(false);
        }

        void Update()
        {
            bool pressed = aimButton.action != null && aimButton.action.IsPressed();
            if (pressed && !Aiming) BeginAim();
            else if (!pressed && Aiming) EndAim(true);
        }

        static bool HoldingFixedDevice(EduHand h) => h && h.IsHolding && h.Held is EduConstrained;

        void BeginAim()
        {
            if (HoldingFixedDevice(EduHand.Left) || HoldingFixedDevice(EduHand.Right))
            {
                EduGuide.Toast("장치를 잡은 상태에서는 텔레포트할 수 없습니다. 먼저 놓으세요.");
                return;
            }
            Aiming = true;
            if (teleportRay) teleportRay.gameObject.SetActive(true);
            if (moveProvider) moveProvider.enabled = false;
            if (EduHand.Left) EduHand.Left.BlockNewSelect(true);
            if (EduHand.Right) EduHand.Right.BlockNewSelect(true);
        }

        void EndAim(bool tryTeleport)
        {
            if (!Aiming) return;
            Aiming = false;
            if (tryTeleport && teleportRay && teleportRay.TryGetCurrent3DRaycastHit(out var hit))
            {
                var anchor = hit.collider.GetComponentInParent<TeleportationAnchor>();
                // 표식 바로 옆 바닥을 가리켜도 가장 가까운 표식(0.8m 이내)으로 이동
                if (!anchor)
                {
                    float best = .8f;
                    foreach (var a in FindObjectsByType<TeleportationAnchor>(FindObjectsSortMode.None))
                    {
                        if (!a.isActiveAndEnabled) continue;
                        var d = Vector3.ProjectOnPlane(a.transform.position - hit.point, Vector3.up).magnitude;
                        if (d < best) { best = d; anchor = a; }
                    }
                }
                if (anchor && anchor.isActiveAndEnabled) TeleportTo(anchor);
                else EduGuide.Toast("빛나는 바닥 표식을 가리킨 채 X를 놓으세요.");
            }
            if (teleportRay) teleportRay.gameObject.SetActive(false);
            if (moveProvider) moveProvider.enabled = true;
            if (EduHand.Left) EduHand.Left.BlockNewSelect(false);
            if (EduHand.Right) EduHand.Right.BlockNewSelect(false);
        }

        /// <summary>지정 표식으로 이동 (시험 코드에서도 호출).</summary>
        public void TeleportTo(TeleportationAnchor anchor)
        {
            var t = anchor.teleportAnchorTransform ? anchor.teleportAnchorTransform : anchor.transform;
            provider.QueueTeleportRequest(new TeleportRequest
            {
                destinationPosition = t.position,
                destinationRotation = t.rotation,
                matchOrientation = MatchOrientation.TargetUpAndForward,
            });
            var p = provider ? provider.GetComponentInParent<EduPitch>() : null; if (p) p.Level();
            TeleportCount++;
            onTeleported?.Invoke();
        }
    }
}
