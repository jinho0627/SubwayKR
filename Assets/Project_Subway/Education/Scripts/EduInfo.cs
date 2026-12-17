using UnityEngine;

namespace SubwayEdu
{
    /// <summary>
    /// 장치 이름과 조작법(가리켰을 때 / 잡았을 때). {hand} 는 '왼손'/'오른손'으로 바뀐다.
    /// reach: 이 장치를 잡을 수 있는 손과의 최대 거리(m). 바닥 근처 콕크처럼 서서 조작하는 장치만 크게 준다.
    /// </summary>
    public class EduInfo : MonoBehaviour
    {
        public string displayName = "장치";
        [TextArea] public string howTo = "{hand} Grip을 누른 채 움직이세요";
        [TextArea] public string heldHint = "";
        public float reach = 0;

        public string HoverText => string.IsNullOrEmpty(howTo) ? displayName : displayName + " — " + howTo;

        public string Format(string s, EduHand hand) => s.Replace("{hand}", hand ? hand.Label : "그 손");
    }
}
