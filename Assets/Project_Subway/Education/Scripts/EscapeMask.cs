using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SubwayEdu
{
    /// <summary>
    /// 화재 대피용 마스크 (훈련용, 포장이 개봉된 상태에서 시작).
    /// 어느 손이든 Grip으로 들기 → 반대 손 Grip으로 정화통 앞마개·뒷마개를 각각 당겨 빼기 →
    /// 두 마개가 모두 빠졌을 때 마스크를 잡은 손의 Trigger로 착용.
    /// Trigger 착용은 '얼굴 밀착 → 조임끈 고정 → 밀착 확인'을 단순화한 것이다.
    /// 착용 후 손은 자유로워지고, 시야 가장자리에 얇은 후드·창 테두리만 보인다.
    /// 수명·산소량·중독 수치는 없다.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class EscapeMask : MonoBehaviour
    {
        public EduPullPart frontCap;
        public EduPullPart backCap;
        public EduMaskVision vision;
        [Header("상태별 모습")]
        [Tooltip("1) 들었을 때: 접힌 후드 + 마개 장착")] public GameObject heldVisual;
        [Tooltip("2) 앞뒤 마개를 뺀 뒤 드러나는 흡입구·연결구")] public GameObject capsOffVisual;

        public UnityEvent onPickedUp = new UnityEvent();
        public UnityEvent onWorn = new UnityEvent();

        public bool Worn { get; private set; }
        public bool CapsRemoved => frontCap && frontCap.Removed && backCap && backCap.Removed;

        XRGrabInteractable grab;
        Rigidbody body;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            grab.selectEntered.AddListener(a =>
            {
                onPickedUp.Invoke();
                var hand = EduHand.LabelOf(a.interactorObject);
                EduGuide.Hint(this, CapsRemoved
                    ? $"마개 제거 완료. {hand} Trigger로 착용하세요."
                    : $"{hand}으로 마스크를 들었습니다. 반대 손 Grip으로 정화통 앞마개와 뒷마개를 하나씩 당겨 빼세요.");
            });
            grab.selectExited.AddListener(a =>
            {
                EduGuide.Hint(this, null);
                if (!Worn && body) { body.isKinematic = false; body.useGravity = true; }
            });
            grab.activated.AddListener(a => TryWear());
            if (frontCap) frontCap.onRemoved.AddListener(CapRemoved);
            if (backCap) backCap.onRemoved.AddListener(CapRemoved);
        }

        void CapRemoved()
        {
            if (capsOffVisual) capsOffVisual.SetActive(frontCap.Removed || backCap.Removed);
            if (CapsRemoved) EduGuide.Toast("앞뒤 마개를 모두 제거했습니다. 마스크를 든 손의 Trigger로 착용하세요.", 4f);
            else EduGuide.Toast($"{(frontCap.Removed ? "앞마개" : "뒷마개")} 제거. 나머지 {(frontCap.Removed ? "뒷마개" : "앞마개")}도 빼세요.", 3f);
        }

        /// <summary>마스크를 든 손의 Trigger (시험 코드에서도 호출).</summary>
        public void TryWear()
        {
            if (Worn) return;
            if (!CapsRemoved) { EduGuide.Toast("앞뒤 마개를 모두 제거하세요."); return; }
            Worn = true;
            if (grab.isSelected) grab.interactionManager.SelectExit(grab.interactorsSelecting[0], grab);


            gameObject.SetActive(false);
            if (vision) vision.Show(true);
            EduSound.PlayAt(EduSound.Click, transform.position);
            EduGuide.Toast("마스크 착용 (단순화): 실제로는 얼굴에 밀착 → 조임끈을 당겨 고정 → 정화통을 손으로 막고 숨을 쉬어 밀착을 확인합니다.", 6f);
            onWorn.Invoke();
        }
    }
}
