using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace SubwayEdu
{
    /// <summary>
    /// 열차 출입문 비상개방장치 (하부 콕크 또는 상부 원형 핸들).
    /// 덮개(EduConstrained) → 내부 레버/핸들(EduConstrained) → 잠금 해제 안내 → (방식별) 공기 빠짐 대기 → 문 잠금 해제.
    /// 레버를 돌려도 문이 자동으로 열리지는 않는다. 해제 후 사용자가 문짝을 손으로 밀어 연다.
    /// 두 장치는 서로 독립이며, 어느 하나만 해제해도 같은 문이 풀린다.
    /// </summary>
    public class EmergencyReleaseDevice : MonoBehaviour
    {
        public enum Kind { LowerCock, UpperHandle }
        public Kind kind;
        public string deviceName = "하부 비상콕크";
        public EduConstrained cover;
        public EduConstrained lever;
        public SlidingDoorPair door;

        [Header("해제 후 안내 (차량·장치마다 다를 수 있음)")]
        [Tooltip("이 체험 모형에서 공기가 빠지는 동안 기다리는 시간(초). 모든 차량에 공통인 값이 아님")]
        public float airReleaseSeconds = 3f;
        [TextArea] public string releasedMessage = "잠금 해제. 공기가 빠지는 소리가 멈출 때까지 잠시 기다리세요.";
        [TextArea] public string readyMessage = "이제 출입문 문짝을 잡고 옆으로 밀어 여세요.";

        [Header("진행 허용 (기관사 안내 전에는 막기)")]
        public bool allowed = true;
        [TextArea] public string notAllowedMessage = "먼저 객차 끝 인터폰으로 기관사에게 알리고 안내를 기다리세요.";

        public UnityEvent onReleased = new UnityEvent();
        public UnityEvent onDoorReady = new UnityEvent();

        public bool Released { get; private set; }

        void Awake()
        {
            if (lever && cover) { lever.requires = cover; lever.requiresMessage = "덮개를 먼저 여세요."; }
            if (lever) lever.onCompleted.AddListener(OnLeverDone);
            if (cover) cover.onCompleted.AddListener(() => EduGuide.Toast($"{deviceName} 덮개가 열렸습니다. 안쪽 {(kind == Kind.LowerCock ? "레버" : "핸들")}를 조작하세요."));
            SetAllowed(allowed);
        }

        public void SetAllowed(bool on)
        {
            allowed = on;
            if (cover) { cover.locked = !on; cover.lockedMessage = notAllowedMessage; }
        }

        void OnLeverDone()
        {
            if (Released) return;
            Released = true;
            onReleased.Invoke();
            EduGuide.Toast($"{deviceName}: {releasedMessage}", airReleaseSeconds + .5f);
            EduSound.PlayAt(EduSound.Hiss, lever.transform.position, .8f);
            StartCoroutine(WaitAir());
        }

        IEnumerator WaitAir()
        {
            yield return new WaitForSeconds(airReleaseSeconds);
            if (door)
            {
                bool first = !door.Unlocked;
                door.Unlock();
                if (first) EduGuide.Toast(readyMessage, 4f);
            }
            onDoorReady.Invoke();
        }
    }
}
