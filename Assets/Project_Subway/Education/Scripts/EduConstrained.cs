using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SubwayEdu
{
    /// <summary>
    /// 벽에 고정된 장치(덮개·레버·핸들·문짝)를 잡은 손의 움직임에 따라 한 축으로만 움직이게 한다.
    /// [수업 Grab(Select) + Transform 응용]
    ///  - 잡는 순간의 손 위치·회전을 기준으로 '변화량'만 계산 → 잡을 때 튀지 않음
    ///  - 지정 축에만 적용하고 [min, max]로 제한 → 벽에서 떨어지거나 관통하지 않음
    ///  - completeAt 을 넘으면 완료(onCompleted). lockWhenComplete 이면 그 자리에 고정
    /// 힘·마찰·관성 같은 물리 시뮬레이션은 하지 않는다.
    /// </summary>
    public class EduConstrained : XRBaseInteractable
    {
        public enum Mode { Rotate, Slide }

        [Header("움직임")]
        public Mode mode = Mode.Rotate;
        [Tooltip("부모 기준 로컬 축 (회전축 또는 미끄러지는 방향)")]
        public Vector3 localAxis = Vector3.right;
        [Tooltip("회전 중심 (부모 기준 로컬 좌표). 비워두면(0,0,0) 자기 위치")]
        public bool useCustomPivot;
        public Vector3 pivotLocal;
        [Tooltip("Rotate: 각도(도) / Slide: 거리(m)")]
        public float min = 0, max = 90;
        [Tooltip("이 값(부호 포함)에 도달하면 완료. min이 음수 쪽이면 음수로 적는다")]
        public float completeAt = 70;
        public bool lockWhenComplete;
        [Tooltip("양방향 어느 쪽으로든 |completeAt| 만큼 돌리면 완료 (방향이 차량마다 다를 수 있는 핸들·레버)")]
        public bool completeEitherWay;
        [Tooltip("손목 비틀기도 회전에 반영 (원형 핸들)")]
        public bool useTwist;

        [Header("잠금")]
        public bool locked;
        [TextArea] public string lockedMessage = "아직 조작할 수 없습니다.";
        public EduConstrained requires;
        [TextArea] public string requiresMessage = "앞 단계를 먼저 하세요.";

        [Header("소리")]
        public AudioSource sfx;

        [Header("이벤트")]
        public UnityEvent onCompleted = new UnityEvent();
        public UnityEvent onGrabbed = new UnityEvent();

        public float Value { get; private set; }
        public bool Completed { get; private set; }
        public bool Held => grabber != null;

        Vector3 restPos; Quaternion restRot;
        IXRSelectInteractor grabber;
        Vector3 grabHandPos; Quaternion grabHandRot; Vector3 grabDir; float grabValue;
        bool moving;

        protected override void Awake()
        {
            base.Awake();
            restPos = transform.localPosition;
            restRot = transform.localRotation;
            if (!useCustomPivot) pivotLocal = restPos;
        }

        Transform Parent => transform.parent;
        Vector3 AxisWorld => (Parent ? Parent.TransformDirection(localAxis) : localAxis).normalized;
        Vector3 PivotWorld => Parent ? Parent.TransformPoint(pivotLocal) : pivotLocal;

        public bool Blocked(out string why)
        {
            why = null;
            if (locked) { why = lockedMessage; return true; }
            if (requires && !requires.Completed) { why = requiresMessage; return true; }
            if (lockWhenComplete && Completed) { why = null; return true; }
            return false;
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            if (Blocked(out var why))
            {
                if (!string.IsNullOrEmpty(why)) EduGuide.Toast(why);
                grabber = null;
                return;
            }
            grabber = args.interactorObject;
            var hand = grabber.GetAttachTransform(this);
            grabHandPos = hand.position;
            grabHandRot = hand.rotation;
            grabDir = Vector3.ProjectOnPlane(grabHandPos - PivotWorld, AxisWorld);
            grabValue = Value;
            onGrabbed.Invoke();
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (args.interactorObject == grabber) grabber = null;
            if (sfx) sfx.Stop();
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic) return;
            // 막힌 상태에서 잡힌 경우 곧바로 놓게 한다 (손이 빈 채로 '잡은 상태'가 남지 않도록)
            if (grabber == null) { if (isSelected && interactionManager != null) interactionManager.SelectExit(interactorsSelecting[0], this); return; }
            var hand = grabber.GetAttachTransform(this);
            float target;
            if (mode == Mode.Slide)
            {
                target = grabValue + Vector3.Dot(hand.position - grabHandPos, AxisWorld);
            }
            else
            {
                float byPos = 0, byTwist = 0;
                var now = Vector3.ProjectOnPlane(hand.position - PivotWorld, AxisWorld);
                if (now.sqrMagnitude > 1e-5f && grabDir.sqrMagnitude > 1e-5f)
                    byPos = Vector3.SignedAngle(grabDir, now, AxisWorld);
                if (useTwist)
                {
                    var delta = hand.rotation * Quaternion.Inverse(grabHandRot);
                    var perp = Vector3.Cross(AxisWorld, Mathf.Abs(Vector3.Dot(AxisWorld, Vector3.up)) > .9f ? Vector3.forward : Vector3.up);
                    byTwist = Vector3.SignedAngle(perp, Vector3.ProjectOnPlane(delta * perp, AxisWorld), AxisWorld);
                }
                // 손을 원호로 움직이든 손목을 돌리든 더 크게 움직인 쪽을 쓴다
                target = grabValue + (Mathf.Abs(byTwist) > Mathf.Abs(byPos) ? byTwist : byPos);
            }
            float before = Value;
            SetValue(target);
            bool nowMoving = Mathf.Abs(Value - before) > (mode == Mode.Slide ? .0008f : .3f);
            if (sfx && nowMoving && !sfx.isPlaying) sfx.Play();
            if (sfx && !nowMoving && moving && sfx.isPlaying) sfx.Stop();
            moving = nowMoving;
        }

        /// <summary>값을 직접 지정 (초기 상태 지정, 시험 코드에서도 사용).</summary>
        public void SetValue(float v)
        {
            Value = Mathf.Clamp(v, min, max);
            if (mode == Mode.Slide)
            {
                transform.localPosition = restPos + localAxis.normalized * Value;
            }
            else
            {
                var q = Quaternion.AngleAxis(Value, localAxis);
                transform.localRotation = q * restRot;
                transform.localPosition = pivotLocal + q * (restPos - pivotLocal);
            }
            bool reached = completeEitherWay ? Mathf.Abs(Value) >= Mathf.Abs(completeAt) - 1e-4f : completeAt >= 0 ? Value >= completeAt - 1e-4f : Value <= completeAt + 1e-4f;
            if (!Completed && reached)
            {
                Completed = true;
                if (lockWhenComplete && grabber != null && interactionManager != null)
                    interactionManager.SelectExit(grabber, this);
                onCompleted.Invoke();
            }
        }

        /// <summary>완료 상태로 바로 맞춘다 (챕터 2 시작 시 열린 문 등).</summary>
        public void SetCompletedInstant(float v)
        {
            SetValue(v);
        }

        public void Unlock() => locked = false;
        public void Lock() => locked = true;
    }
}
