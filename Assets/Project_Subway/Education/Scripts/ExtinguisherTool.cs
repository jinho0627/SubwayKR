using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SubwayEdu
{
    /// <summary>분말이 닿으면 진압값이 쌓이는 대상 (작은 화재, 연습 표적).</summary>
    public interface ISprayTarget
    {
        void ApplySpray(float seconds);
        bool Done { get; }
    }

    /// <summary>
    /// 소화기 (사용자가 최종 선택한 단순화 방식).
    /// 1) Grip으로 본체를 든다 (어느 손이든)  2) 반대 손 Grip으로 안전핀을 당겨 뺀다 (EduPullPart)
    /// 3) 핀이 빠지면 본체를 든 손을 '주 사용 손'으로 정하고 자동으로 노즐 사용 자세로 바꾼다 (다시 잡기)
    /// 4) 주 사용 손의 Trigger(Activate)를 누르는 동안 분사, 놓으면 멈춤
    /// 실제 소화기는 손잡이를 눌러 호스를 조준한다. 노즐 Trigger와 자동 자세는 VR 조작 단순화다.
    /// 분사 판정: 노즐 방향 Sphere Cast가 벽·기둥에 가리지 않고 불 하단 목표에 닿는 동안만 진압값 누적.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class ExtinguisherTool : MonoBehaviour
    {
        public EduPullPart pin;
        [Tooltip("평소 들고 다니는 손잡이 위치")]
        public Transform carryAttach;
        [Tooltip("사용 자세: 손이 노즐을 잡는 위치 (forward = 분사 방향)")]
        public Transform useAttach;
        public Transform nozzleTip;
        public GameObject storedHose;
        public GameObject useHose;
        public ParticleSystem powder;
        public AudioSource sprayAudio;

        [Header("분사 판정")]
        public float range = 4.5f;
        public float radius = 0.12f;

        public UnityEvent onPickedUp = new UnityEvent();
        public UnityEvent onUsePose = new UnityEvent();
        public UnityEvent onSprayStarted = new UnityEvent();

        public bool PinRemoved => pin && pin.Removed;
        public bool Spraying { get; private set; }
        public bool InUsePose { get; private set; }
        public bool Held => grab && grab.isSelected;
        public float SprayedOnTarget { get; private set; }

        XRGrabInteractable grab;
        Rigidbody body;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            grab.attachTransform = carryAttach;
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
            grab.activated.AddListener(a => StartSpray(a.interactorObject));
            grab.deactivated.AddListener(a => StopSpray());
            if (pin) pin.onRemoved.AddListener(OnPinRemoved);
            if (useHose) useHose.SetActive(false);
            if (powder) powder.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void OnGrab(SelectEnterEventArgs a)
        {
            onPickedUp.Invoke();
            var hand = EduHand.LabelOf(a.interactorObject);
            if (PinRemoved) EduGuide.Hint(this, $"{hand} Trigger: 분사 (손을 움직여 불의 아래쪽을 조준)");
            else EduGuide.Hint(this, $"{hand}으로 본체를 들었습니다. 반대 손 Grip으로 안전핀을 잡아 당기세요.");
        }

        void OnRelease(SelectExitEventArgs a)
        {
            StopSpray();
            EduGuide.Hint(this, null);
            // 내려놓으면 바닥에 떨어지도록 (XR Grab은 원래 고정 상태로 되돌리므로 다시 설정)
            if (body && !switching) { body.isKinematic = false; body.useGravity = true; }
        }

        bool switching;

        void OnPinRemoved()
        {
            EduSound.PlayAt(EduSound.Click, transform.position);
            if (grab.isSelected) SwitchToUsePose(grab.interactorsSelecting[0]);
            else { ApplyUsePoseVisual(); }
        }

        /// <summary>본체를 든 손을 주 사용 손으로 정하고 노즐 사용 자세로 다시 잡게 한다.</summary>
        void SwitchToUsePose(IXRSelectInteractor owner)
        {
            var mgr = grab.interactionManager;
            switching = true;
            mgr.SelectExit(owner, grab);
            ApplyUsePoseVisual();
            mgr.SelectEnter(owner, grab);
            switching = false;
            EduGuide.Toast($"안전핀 제거! 노즐 사용 자세로 바뀌었습니다. {EduHand.LabelOf(owner)} Trigger를 누르는 동안 분사됩니다.", 4.5f);
            onUsePose.Invoke();
        }

        void ApplyUsePoseVisual()
        {
            InUsePose = true;
            grab.attachTransform = useAttach;
            if (storedHose) storedHose.SetActive(false);
            if (useHose) useHose.SetActive(true);
        }

        void StartSpray(IXRInteractor who)
        {
            if (!PinRemoved) { EduGuide.Toast("안전핀을 먼저 제거하세요. (반대 손 Grip으로 핀을 잡아 당기기)"); return; }
            if (!InUsePose) return;
            Spraying = true;
            if (powder) powder.Play();
            if (sprayAudio) { sprayAudio.clip = EduSound.Spray; sprayAudio.loop = true; sprayAudio.Play(); }
            onSprayStarted.Invoke();
        }

        void StopSpray()
        {
            if (!Spraying) return;
            Spraying = false;
            if (powder) powder.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (sprayAudio) sprayAudio.Stop();
        }

        /// <summary>시험 코드용: 분사 시작/정지.</summary>
        public void TestSpray(bool on) { if (on) StartSpray(null); else StopSpray(); }

        void Update()
        {
            if (!Spraying || !nozzleTip) return;
            var origin = nozzleTip.position;
            var dir = nozzleTip.forward;
            int n = Physics.SphereCastNonAlloc(origin, radius, dir, hits, range, ~0, QueryTriggerInteraction.Collide);
            float solid = range; ISprayTarget target = null; float targetDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<EduHand>() || h.collider.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>()) continue;
                var t = h.collider.GetComponentInParent<ISprayTarget>();
                if (h.collider.isTrigger)
                {
                    if (t != null && h.distance < targetDist) { target = t; targetDist = h.distance; }
                    continue;
                }
                if (h.distance < solid) solid = h.distance;
            }
            // 벽·기둥이 목표보다 앞에 있으면 닿지 않은 것으로 본다
            if (target != null && targetDist <= solid + .05f && !target.Done)
            {
                target.ApplySpray(Time.deltaTime);
                SprayedOnTarget += Time.deltaTime;
            }
        }
    }
}
