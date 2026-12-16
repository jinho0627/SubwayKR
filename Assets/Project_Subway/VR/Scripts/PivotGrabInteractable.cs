using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SubwayVR
{
    /// <summary>
    /// 회전 중심(Pivot) 오브젝트에 붙여서 손으로 잡고 돌리는 부품을 만든다.
    /// 덮개(경첩), 비상콕크 레버, 원형 비상핸들, 비상조명등함 아크릴 덮개에 공통으로 쓴다.
    /// 잡은 손의 위치를 회전축에 수직인 평면에 투영해서 각도를 계산하고 [minAngle, maxAngle]로 제한한다.
    /// </summary>
    public class PivotGrabInteractable : XRBaseInteractable
    {
        [Header("회전 설정 (Pivot 로컬 축 기준)")]
        public Vector3 localAxis = Vector3.right;
        public float minAngle = 0f;
        public float maxAngle = 100f;
        [Tooltip("이 각도(절댓값)를 넘으면 완료로 판정")]
        public float completeAngle = 70f;
        [Tooltip("완료되면 그 자리에서 고정")]
        public bool lockWhenComplete = false;
        [Tooltip("완료 후 이 각도로 부드럽게 맞춤 (NaN이면 사용 안 함)")]
        public float snapAngleOnComplete = float.NaN;

        [Header("선행 조건")]
        [Tooltip("이 부품이 완료되기 전에는 잡을 수 없음 (예: 덮개를 열어야 손잡이를 돌릴 수 있음)")]
        public PivotGrabInteractable requires;
        [Tooltip("외부에서 잠금 (시나리오가 허용할 때까지)")]
        public bool locked;

        [Header("이벤트")]
        public UnityEvent onCompleted = new UnityEvent();
        public UnityEvent onGrabbed = new UnityEvent();

        public float Angle { get; private set; }
        public bool Completed { get; private set; }

        Quaternion restRotation;
        IXRSelectInteractor grabber;
        Vector3 grabDir;
        float grabAngle;

        protected override void Awake()
        {
            base.Awake();
            restRotation = transform.localRotation;
        }

        Vector3 WorldAxis
        {
            get
            {
                var parentRot = transform.parent ? transform.parent.rotation : Quaternion.identity;
                return (parentRot * restRotation * localAxis).normalized;
            }
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
        {
            if (locked) return false;
            if (requires != null && !requires.Completed) return false;
            if (lockWhenComplete && Completed) return false;
            return base.IsSelectableBy(interactor);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            grabber = args.interactorObject;
            grabDir = HandDirection();
            grabAngle = Angle;
            onGrabbed.Invoke();
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (args.interactorObject == grabber) grabber = null;
        }

        Vector3 HandDirection()
        {
            var hand = grabber.GetAttachTransform(this).position;
            return Vector3.ProjectOnPlane(hand - transform.position, WorldAxis);
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic) return;
            if (grabber != null)
            {
                var now = HandDirection();
                if (now.sqrMagnitude > 1e-6f && grabDir.sqrMagnitude > 1e-6f)
                    SetAngle(grabAngle + Vector3.SignedAngle(grabDir, now, WorldAxis));
            }
            else if (Completed && !float.IsNaN(snapAngleOnComplete))
            {
                SetAngle(Mathf.MoveTowards(Angle, snapAngleOnComplete, 180f * Time.deltaTime));
            }
        }

        /// <summary>스크립트/디버그에서 직접 각도를 지정할 때도 사용.</summary>
        public void SetAngle(float a)
        {
            Angle = Mathf.Clamp(a, minAngle, maxAngle);
            transform.localRotation = restRotation * Quaternion.AngleAxis(Angle, localAxis);
            if (!Completed && Mathf.Abs(Angle) >= completeAngle)
            {
                Completed = true;
                if (lockWhenComplete && grabber != null && interactionManager != null)
                    interactionManager.SelectExit(grabber, this);
                onCompleted.Invoke();
            }
        }

        /// <summary>키보드 디버그용: 한 번에 완료 각도까지 돌린다.</summary>
        public void ForceComplete()
        {
            float target = Mathf.Abs(maxAngle) >= Mathf.Abs(minAngle) ? maxAngle : minAngle;
            SetAngle(Mathf.Sign(target) * Mathf.Max(completeAngle, Mathf.Abs(Angle)));
        }

        public void ResetPart()
        {
            Completed = false;
            SetAngle(0);
            Completed = false;
        }
    }
}
