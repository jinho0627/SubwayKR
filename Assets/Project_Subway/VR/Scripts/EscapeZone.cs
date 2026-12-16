using UnityEngine;
using UnityEngine.Events;

namespace SubwayVR
{
    /// <summary>
    /// 사용자의 머리(메인 카메라)가 이 BoxCollider 영역 안에 들어오면 이벤트를 보낸다.
    /// 물리 트리거 대신 위치 비교를 써서 XR Origin에 Rigidbody가 없어도 동작한다.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class EscapeZone : MonoBehaviour
    {
        public UnityEvent onEntered = new UnityEvent();
        public bool Reached { get; private set; }
        BoxCollider box;
        Transform head;

        void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        public bool Contains(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world) - box.center;
            var h = box.size * .5f;
            return Mathf.Abs(p.x) <= h.x && Mathf.Abs(p.y) <= h.y && Mathf.Abs(p.z) <= h.z;
        }

        void Update()
        {
            if (Reached) return;
            if (!head) { var cam = Camera.main; if (cam) head = cam.transform; else return; }
            if (Contains(head.position))
            {
                Reached = true;
                onEntered.Invoke();
            }
        }

        void OnDrawGizmos()
        {
            var b = GetComponent<BoxCollider>();
            if (!b) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0, 1, .4f, .25f);
            Gizmos.DrawCube(b.center, b.size);
        }
    }
}
