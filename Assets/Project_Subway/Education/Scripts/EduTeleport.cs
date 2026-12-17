using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace SubwayEdu
{
    /// <summary>
    /// 연습 씬 전용 지정 지점 텔레포트 (Teleportation Anchor + Teleportation Provider).
    /// 왼손에서 항상 가는 조준선이 나가고(잡기 거리와 상관없이 최대 maxDistance m),
    /// 빛나는 바닥 표식(또는 그 근처 1m 안)을 가리키면 선이 하늘색으로 바뀐다. 그때 X를 누르면 바로 이동한다.
    /// 고정 장치를 잡고 있으면 이동하지 않는다. 챕터 1·2에는 이 컴포넌트가 없다.
    /// </summary>
    public class EduTeleport : MonoBehaviour
    {
        [Tooltip("사용하지 않음 (예전 XRI 레이). 켜지지 않게 꺼 둔다")]
        public XRRayInteractor teleportRay;
        public TeleportationProvider provider;
        public Behaviour moveProvider;
        public InputActionProperty aimButton = new InputActionProperty(new InputAction("Teleport", InputActionType.Button, "<XRController>{LeftHand}/primaryButton"));
        public float maxDistance = 40f;
        public float snapRadius = 1.0f;

        public bool Aiming => target;
        public int TeleportCount { get; private set; }
        public System.Action onTeleported;

        LineRenderer line;
        Transform marker;
        TeleportationAnchor target;
        static readonly Color Idle = new Color(1, 1, 1, .25f), Hot = new Color(.3f, .95f, 1f, .95f);

        void OnEnable()
        {
            aimButton.action?.Enable();
            if (teleportRay) teleportRay.gameObject.SetActive(false);
            if (!line)
            {
                var g = new GameObject("TeleportAimLine");
                g.transform.SetParent(transform, false);
                line = g.AddComponent<LineRenderer>();
                line.useWorldSpace = true; line.positionCount = 2; line.widthMultiplier = .006f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                line.sharedMaterial = new Material(sh);
                var m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(m.GetComponent<Collider>());
                m.name = "TeleportAimMarker"; m.transform.SetParent(transform, false); m.transform.localScale = new Vector3(.5f, .005f, .5f);
                m.GetComponent<Renderer>().sharedMaterial = line.sharedMaterial;
                marker = m.transform;
            }
        }

        void OnDisable()
        {
            aimButton.action?.Disable();
            if (line) line.enabled = false;
            if (marker) marker.gameObject.SetActive(false);
        }

        void Update()
        {
            var hand = EduHand.Left;
            if (!hand || !hand.gameObject.activeInHierarchy) { line.enabled = false; marker.gameObject.SetActive(false); target = null; return; }
            var o = hand.transform.position; var d = hand.transform.forward;
            var end = o + d * maxDistance;
            target = null;
            if (Physics.Raycast(o, d, out var hit, maxDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                target = hit.collider.GetComponentInParent<TeleportationAnchor>();
                if (!target || !target.isActiveAndEnabled)
                {
                    target = null; float best = snapRadius;
                    foreach (var a in FindObjectsByType<TeleportationAnchor>(FindObjectsSortMode.None))
                    {
                        if (!a.isActiveAndEnabled) continue;
                        var dd = Vector3.ProjectOnPlane(a.transform.position - hit.point, Vector3.up).magnitude;
                        if (dd < best && Mathf.Abs(a.transform.position.y - hit.point.y) < .6f) { best = dd; target = a; }
                    }
                }
            }
            line.enabled = true;
            line.SetPosition(0, o); line.SetPosition(1, end);
            var c = target ? Hot : Idle; line.startColor = c; line.endColor = c;
            marker.gameObject.SetActive(target);
            if (target) marker.position = target.transform.position + Vector3.up * .03f;

            if (aimButton.action != null && aimButton.action.WasPressedThisFrame())
            {
                if (HoldingFixedDevice(EduHand.Left) || HoldingFixedDevice(EduHand.Right))
                    EduGuide.Toast("장치를 잡은 상태에서는 텔레포트할 수 없습니다. 먼저 놓으세요.");
                else if (target) TeleportTo(target);
                else EduGuide.Toast("왼손 조준선을 빛나는 바닥 표식에 맞추고 X를 누르세요.");
            }
        }

        static bool HoldingFixedDevice(EduHand h) => h && h.IsHolding && h.Held is EduConstrained;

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