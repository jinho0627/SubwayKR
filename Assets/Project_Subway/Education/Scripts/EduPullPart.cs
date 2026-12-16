using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SubwayEdu
{
    /// <summary>
    /// 본체에 끼워진 작은 부품(소화기 안전핀, 정화통 앞·뒤 마개).
    /// 본체를 한 손으로 든 상태에서 반대 손 Grip으로 잡고 당기면 일정 거리에서 빠진다.
    /// 빠지기 전에는 손을 따라가지 않고 제자리에 있다 (trackPosition/Rotation 끔),
    /// 빠진 뒤에는 일반 XR Grab Interactable 처럼 손에 들리고, 놓으면 떨어진다.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class EduPullPart : MonoBehaviour
    {
        public string partName = "안전핀";
        [Tooltip("이 부품이 끼워진 본체. 본체를 다른 손이 들고 있어야 뺄 수 있다")]
        public XRGrabInteractable owner;
        [TextArea] public string ownerNotHeldMessage = "본체를 먼저 다른 손으로 드세요.";
        [Tooltip("손을 이만큼(m) 떼면 빠진다")]
        public float pullDistance = 0.06f;
        public AudioSource sfx;
        public UnityEvent onRemoved = new UnityEvent();

        public bool Removed { get; private set; }

        XRGrabInteractable grab;
        Rigidbody body;
        UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor puller;
        Vector3 startHandLocal;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            grab.trackPosition = false;
            grab.trackRotation = false;
            grab.throwOnDetach = false;
            grab.unparentTransformOnGrab = false; // 빠지기 전에는 본체에 붙어 있음
            grab.retainTransformParent = true;
            if (body) { body.isKinematic = true; body.useGravity = false; }
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
        }

        void OnGrab(SelectEnterEventArgs a)
        {
            if (Removed) return;
            bool ownerHeldByOther = owner && owner.isSelected && !owner.interactorsSelecting.Contains(a.interactorObject);
            if (!ownerHeldByOther)
            {
                EduGuide.Toast(ownerNotHeldMessage);
                puller = null;
                return;
            }
            puller = a.interactorObject;
            startHandLocal = owner.transform.InverseTransformPoint(puller.GetAttachTransform(grab).position);
            EduGuide.Toast($"{EduHand.LabelOf(puller)}으로 {partName}을(를) 잡았습니다. 본체에서 당겨 빼세요.", 2.5f);
        }

        void OnRelease(SelectExitEventArgs a)
        {
            if (a.interactorObject == puller) puller = null;
            if (Removed && body)
            {
                // XR Grab이 잡기 전 상태(고정)로 되돌리므로, 빠진 부품은 떨어지도록 다시 설정
                body.isKinematic = false;
                body.useGravity = true;
            }
        }

        void Update()
        {
            if (Removed || !owner) return;
            if (puller == null) { if (grab.isSelected) grab.interactionManager.SelectExit(grab.interactorsSelecting[0], grab); return; }
            // 본체 기준으로 손이 얼마나 멀어졌는지 (본체를 든 손이 움직여도 상대 거리로 판단)
            var now = owner.transform.InverseTransformPoint(puller.GetAttachTransform(grab).position);
            if ((now - startHandLocal).magnitude * owner.transform.lossyScale.x >= pullDistance) Detach();
        }

        /// <summary>본체에서 분리 (시험 코드에서도 호출).</summary>
        public void Detach()
        {
            if (Removed) return;
            Removed = true;
            transform.SetParent(null, true);
            grab.retainTransformParent = false;
            grab.unparentTransformOnGrab = true;
            grab.trackPosition = true;
            grab.trackRotation = true;
            if (sfx) sfx.Play();
            onRemoved.Invoke();
        }
    }
}
