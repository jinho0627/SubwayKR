using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SubwayVR
{
    /// <summary>
    /// 좌우로 열리는 문 한 쌍(열차 출입문, 스크린도어).
    /// 잠금 해제 후 사용자가 문 틈을 잡고 옆으로 밀면 열린다. 일정 이상 밀면 끝까지 자동으로 열린다.
    /// 이 컴포넌트가 붙은 오브젝트의 BoxCollider가 "손으로 잡는 영역"이 된다.
    /// </summary>
    public class SlidingDoor : XRBaseInteractable
    {
        [System.Serializable]
        public class Leaf
        {
            public Transform transform;
            [Tooltip("완전히 열렸을 때 월드 좌표 이동량")]
            public Vector3 openOffset;
            [HideInInspector] public Vector3 closedPosition;
        }

        public List<Leaf> leaves = new List<Leaf>();
        [Tooltip("손을 이 방향(월드)으로 움직이면 열림. 두 문짝이 반대로 열리므로 손 이동량의 절댓값을 사용")]
        public Vector3 slideAxis = Vector3.forward;
        [Tooltip("문짝 하나가 열리는 거리 (m)")]
        public float travel = 0.65f;
        [Tooltip("이 비율 이상 밀면 끝까지 자동으로 열림")]
        public float autoOpenAt = 0.25f;
        [Tooltip("잠금 해제(공기 배출) 직후 벌어지는 틈 비율")]
        public float releasedGap = 0.06f;
        public float autoSpeed = 0.8f;

        public bool unlocked;
        public UnityEvent onOpened = new UnityEvent();
        public UnityEvent onUnlocked = new UnityEvent();

        public float Openness { get; private set; }
        public bool IsOpen { get; private set; }

        IXRSelectInteractor grabber;
        Vector3 grabStart;
        float grabOpenness;
        bool autoOpening;

        protected override void Awake()
        {
            base.Awake();
            foreach (var l in leaves)
                if (l.transform) l.closedPosition = l.transform.position;
        }

        public void Unlock()
        {
            if (unlocked) return;
            unlocked = true;
            Openness = Mathf.Max(Openness, releasedGap);
            Apply();
            onUnlocked.Invoke();
        }

        public void OpenFully()
        {
            if (!unlocked) Unlock();
            autoOpening = true;
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor) => unlocked && !IsOpen && base.IsSelectableBy(interactor);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            grabber = args.interactorObject;
            grabStart = grabber.GetAttachTransform(this).position;
            grabOpenness = Openness;
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (args.interactorObject == grabber) grabber = null;
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic || IsOpen) return;
            if (grabber != null && !autoOpening)
            {
                float moved = Mathf.Abs(Vector3.Dot(grabber.GetAttachTransform(this).position - grabStart, slideAxis.normalized));
                // 양쪽 문을 동시에 미는 효과를 주기 위해 손 이동량의 2배를 열림량으로 사용
                Openness = Mathf.Clamp01(Mathf.Max(grabOpenness, grabOpenness + 2f * moved / travel));
                if (Openness >= autoOpenAt) autoOpening = true;
                Apply();
            }
            if (autoOpening)
            {
                Openness = Mathf.MoveTowards(Openness, 1f, autoSpeed * Time.deltaTime);
                Apply();
                if (Openness >= 1f)
                {
                    IsOpen = true;
                    if (grabber != null && interactionManager != null) interactionManager.SelectExit(grabber, this);
                    foreach (var c in colliders) if (c) c.enabled = false;
                    onOpened.Invoke();
                }
            }
        }

        void Apply()
        {
            foreach (var l in leaves)
                if (l.transform) l.transform.position = l.closedPosition + l.openOffset * Openness;
        }
    }
}
