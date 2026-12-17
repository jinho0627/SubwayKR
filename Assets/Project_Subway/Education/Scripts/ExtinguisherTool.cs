using System.Linq;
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
    /// 소화기 (두 손 사용).
    /// 1) Grip으로 본체 손잡이를 든다 (어느 손이든)  2) 반대 손 Grip으로 안전핀을 당겨 뺀다 (EduPullPart)
    /// 3) 반대 손 Grip으로 호스 끝 노즐을 잡는다 → 노즐이 그 손을 따라가고 호스가 늘어난다
    /// 4) 노즐을 잡은 손 Trigger를 누르는 동안 분사, 놓으면 멈춤 (실제로는 본체 손잡이를 쥐어 분사: Trigger는 VR 단순화)
    /// 분사 판정: 노즐 방향 Sphere Cast가 벽·기둥에 가리지 않고 불 하단 목표에 닿는 동안만 진압값 누적.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class ExtinguisherTool : MonoBehaviour, UnityEngine.XR.Interaction.Toolkit.Filtering.IXRSelectFilter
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

        [Header("두 손 노즐")]
        public XRSimpleInteractable nozzleGrip;
        [Tooltip("손에 든 노즐 모양 (NozzleTip과 같은 부모 아래, 손을 따라감)")]
        public Transform heldNozzle;
        public LineRenderer hoseLine;
        [Tooltip("본체 쪽 호스 시작점")]
        public Transform hoseRoot;

        public UnityEvent onPickedUp = new UnityEvent();
        public UnityEvent onUsePose = new UnityEvent();
        public UnityEvent onSprayStarted = new UnityEvent();

        public bool PinRemoved => pin && pin.Removed;
        public bool Spraying { get; private set; }
        public bool InUsePose => NozzleHand != null;
        public IXRSelectInteractor NozzleHand { get; private set; }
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
            grab.selectFilters.Add(this); // 이미 든 본체를 반대 손이 빼앗지 않게 (그 손은 핀·노즐을 잡음)
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
            grab.activated.AddListener(a => { if (!InUsePose) EduGuide.Toast(PinRemoved ? "반대 손 Grip으로 호스 끝 노즐을 잡고, 그 손 Trigger로 분사하세요." : "안전핀을 먼저 제거하세요. (반대 손 Grip으로 핀을 잡아 당기기)"); });
            if (pin) pin.onRemoved.AddListener(OnPinRemoved);
            if (useHose) useHose.SetActive(false);
            if (heldNozzle) heldNozzle.gameObject.SetActive(false);
            if (hoseLine) hoseLine.enabled = false;
            if (nozzleGrip)
            {
                nozzleGrip.selectEntered.AddListener(OnNozzleGrab);
                nozzleGrip.selectExited.AddListener(a => ReleaseNozzle());
                nozzleGrip.activated.AddListener(a => StartSpray(a.interactorObject));
                nozzleGrip.deactivated.AddListener(a => StopSpray());
            }
            if (powder) powder.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void OnGrab(SelectEnterEventArgs a)
        {
            onPickedUp.Invoke();
            var hand = EduHand.LabelOf(a.interactorObject);
            if (PinRemoved) EduGuide.Hint(this, $"{hand}으로 본체를 들었습니다. 반대 손 Grip으로 호스 끝 노즐을 잡으세요.");
            else EduGuide.Hint(this, $"{hand}으로 본체를 들었습니다. 반대 손 Grip으로 안전핀을 잡아 당기세요.");
        }

        void OnRelease(SelectExitEventArgs a)
        {
            StopSpray();
            EduGuide.Hint(this, null);
            if (NozzleHand != null && nozzleGrip && nozzleGrip.isSelected) nozzleGrip.interactionManager.SelectExit(NozzleHand, nozzleGrip);
            ReleaseNozzle();
            // 내려놓으면 바닥에 떨어지도록 (XR Grab은 원래 고정 상태로 되돌리므로 다시 설정)
            if (body && !switching) { body.isKinematic = false; body.useGravity = true; }
        }

        bool switching;

        public bool canProcess => isActiveAndEnabled;
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
            => !grab.isSelected || grab.interactorsSelecting.Contains(interactor);

        void OnPinRemoved()
        {
            EduSound.PlayAt(EduSound.Click, transform.position);
            if (grab.isSelected)
                EduGuide.Toast($"안전핀 제거! 반대 손 Grip으로 호스 끝 노즐을 잡으세요. 노즐을 잡은 손 Trigger로 분사합니다.", 4.5f);
        }

        void OnNozzleGrab(SelectEnterEventArgs a)
        {
            var mgr = nozzleGrip.interactionManager;
            string why = null;
            if (!grab.isSelected) why = "소화기 본체를 먼저 한 손으로 드세요.";
            else if (grab.interactorsSelecting.Contains(a.interactorObject)) why = "본체를 든 손이 아닌 반대 손으로 노즐을 잡으세요.";
            else if (!PinRemoved) why = "안전핀을 먼저 제거하세요.";
            if (why != null) { EduGuide.Toast(why); mgr.SelectExit(a.interactorObject, nozzleGrip); return; }
            NozzleHand = a.interactorObject;
            if (storedHose) storedHose.SetActive(false);
            if (heldNozzle) heldNozzle.gameObject.SetActive(true);
            if (hoseLine) hoseLine.enabled = true;
            EduGuide.Hint(this, $"{EduHand.LabelOf(a.interactorObject)} Trigger: 분사 (노즐로 불의 아래쪽을 조준)");
            onUsePose.Invoke();
            LateUpdate();
        }

        void ReleaseNozzle()
        {
            if (NozzleHand == null) return;
            StopSpray();
            NozzleHand = null;
            if (storedHose) storedHose.SetActive(true);
            if (heldNozzle) heldNozzle.gameObject.SetActive(false);
            if (hoseLine) hoseLine.enabled = false;
        }

        void LateUpdate()
        {
            if (NozzleHand == null || !heldNozzle) return;
            var at = NozzleHand.GetAttachTransform(nozzleGrip);
            heldNozzle.SetPositionAndRotation(at.position, at.rotation);
            if (hoseLine && hoseRoot)
            {
                var a = hoseRoot.position; var b = heldNozzle.TransformPoint(new Vector3(0, 0, -.11f));
                var sag = Vector3.down * Mathf.Clamp(Vector3.Distance(a, b) * .35f, .05f, .4f);
                const int n = 12; hoseLine.positionCount = n;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f);
                    hoseLine.SetPosition(i, Vector3.Lerp(a, b, t) + sag * (4 * t * (1 - t)));
                }
            }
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
        /// <summary>시험 코드용: 노즐을 잡은 상태로 만든다.</summary>
        public void TestHoldNozzle(IXRSelectInteractor hand) { if (nozzleGrip) nozzleGrip.interactionManager.SelectEnter(hand, nozzleGrip); }

        void Update()
        {
            LateUpdate(); // 노즐을 이번 프레임 손 위치로 먼저 맞춘 뒤 조준 판정 (한 프레임 늦은 조준 방지)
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
