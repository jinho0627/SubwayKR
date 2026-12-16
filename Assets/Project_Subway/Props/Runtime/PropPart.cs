using UnityEngine;

namespace SubwayVR.Props
{
    /// <summary>
    /// 비상설비 프롭에서 나중에 상호작용을 붙일 부품 표시.
    /// 피벗(이 오브젝트의 위치)이 회전축/누름 기준점이고, axis·min·max 로 동작 범위를 적어 둔다.
    /// 예) 문 = Hinge(축 y, 0~110도), 버튼 = Button(축 -z, 0~0.01m), 소화기 = Grab.
    /// </summary>
    public class PropPart : MonoBehaviour
    {
        public enum Kind { Button, Hinge, Slide, Grab, Lamp, Bell, Switch }

        public Kind kind = Kind.Grab;
        [Tooltip("회전축(Hinge) 또는 이동 방향(Button/Slide), 로컬 좌표")] public Vector3 axis = Vector3.up;
        [Tooltip("Hinge: 각도(도), Slide/Button: 거리(m)")] public float min, max = 90;
        [Tooltip("이 부품이 동작했을 때 보낼 시나리오 이벤트 id (선택)")] public string eventId;
        [TextArea] public string note;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = kind == Kind.Hinge ? Color.yellow : kind == Kind.Grab ? Color.cyan : Color.magenta;
            Gizmos.DrawLine(transform.position, transform.position + transform.TransformDirection(axis.normalized) * .2f);
            Gizmos.DrawWireSphere(transform.position, .015f);
        }
    }
}
