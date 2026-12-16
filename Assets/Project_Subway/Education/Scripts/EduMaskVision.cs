using UnityEngine;

namespace SubwayEdu
{
    /// <summary>
    /// 마스크 착용 시야 표현. 카메라 자식으로 붙은 얇은 후드·창 테두리(가장자리만)를 켠다.
    /// 중앙 시야와 자막은 가리지 않으며, 헤드셋 추적은 그대로 유지된다(카메라는 건드리지 않음).
    /// </summary>
    public class EduMaskVision : MonoBehaviour
    {
        public GameObject frame;
        public bool Worn { get; private set; }

        void Awake() { if (frame) frame.SetActive(false); }

        public void Show(bool on)
        {
            Worn = on;
            if (frame) frame.SetActive(on);
        }
    }
}
