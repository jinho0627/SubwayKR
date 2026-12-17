using UnityEngine;
using UnityEngine.Events;

namespace SubwayEdu
{
    /// <summary>
    /// 도착 판정 구역 (2장 Collider·Trigger). 플레이어 머리(EduHeadMarker)가 들어오면 onEntered.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class EduZone : MonoBehaviour
    {
        public string zoneName = "구역";
        [TextArea] public string enterMessage;
        public UnityEvent onEntered = new UnityEvent();
        public bool Inside { get; private set; }
        public bool Visited { get; private set; }

        void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

        void OnTriggerEnter(Collider other)
        {
            if (!other.GetComponent<EduHeadMarker>() || Inside) return;
            Enter();
        }

        // 물리 Trigger 이벤트가 오지 않는 경우(텔레포트 직후 등)를 대비해 머리 위치가 상자 안인지도 매 프레임 확인
        BoxCollider box;
        void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }
        void Update()
        {
            var cam = Camera.main;
            if (!cam || !box) return;
            bool now = box.bounds.Contains(cam.transform.position);
            if (now && !Inside) Enter();
            else if (!now && Inside) Inside = false;
        }

        void Enter()
        {
            Inside = true;
            bool first = !Visited;
            Visited = true;
            if (first && !string.IsNullOrEmpty(enterMessage)) EduGuide.Toast(enterMessage, 5f);
            onEntered.Invoke();
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<EduHeadMarker>()) Inside = false;
        }
    }
}
