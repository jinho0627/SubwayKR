using UnityEngine;

namespace SubwayVR
{
    /// <summary>
    /// 출입문 하나에 딸린 비상개방장치(하부 콕크 또는 상부 핸들) 한 개.
    /// 덮개를 열고 손잡이를 돌리면 연결된 열차 출입문의 잠금이 풀린다.
    /// 같은 출입문에 장치가 두 개(하부/상부) 있으므로 어느 쪽이든 하나만 조작하면 된다.
    /// </summary>
    public class EmergencyDoorDevice : MonoBehaviour
    {
        public enum Kind { LowerCock, UpperHandle }
        public Kind kind;
        public int doorIndex;
        public PivotGrabInteractable cover;
        public PivotGrabInteractable handle;
        public SlidingDoor trainDoor;

        public bool Released => handle != null && handle.Completed;
        public string DisplayName => kind == Kind.LowerCock ? "하부 비상콕크" : "상부 비상핸들";

        void Start()
        {
            if (handle != null)
            {
                handle.requires = cover;
                handle.onCompleted.AddListener(() => { if (trainDoor) trainDoor.Unlock(); });
            }
        }
    }
}
