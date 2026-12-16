using UnityEngine;

namespace SubwayEdu
{
    /// <summary>
    /// XR 카메라(머리)에 붙이는 작은 Trigger Collider + Kinematic Rigidbody.
    /// EduZone 이 OnTriggerEnter 로 '플레이어가 들어왔는지'를 알 수 있게 한다.
    /// </summary>
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public class EduHeadMarker : MonoBehaviour
    {
        void Reset()
        {
            var s = GetComponent<SphereCollider>(); s.isTrigger = true; s.radius = .12f;
            var r = GetComponent<Rigidbody>(); r.isKinematic = true; r.useGravity = false;
        }
    }
}
