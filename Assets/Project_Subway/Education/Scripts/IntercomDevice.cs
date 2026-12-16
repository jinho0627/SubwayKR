using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SubwayEdu
{
    /// <summary>
    /// 객차 끝 비상인터폰 (버튼·스피커형). 덮개를 열고 호출 버튼을 누르면
    /// 미리 작성한 신고 문장과 기관사 응답 자막을 순서대로 보여준다.
    /// 실제 음성인식·통신은 없는 가상의 통화이다.
    /// </summary>
    public class IntercomDevice : MonoBehaviour
    {
        public EduConstrained cover;
        public XRSimpleInteractable callButton;
        public Transform buttonCap;
        public AudioSource speaker;

        [Header("대화 (씬마다 Inspector에서 작성)")]
        [TextArea] public string reportLine = "(나) 기관사님, 객차 안에 비상상황이 있습니다.";
        [TextArea] public string[] driverLines = { "(기관사) 확인했습니다. 안내 방송을 기다려 주세요." };
        public float lineSeconds = 3.5f;

        public UnityEvent onCallStarted = new UnityEvent();
        public UnityEvent onCallFinished = new UnityEvent();

        public bool Calling { get; private set; }
        public bool Finished { get; private set; }

        void Awake()
        {
            if (callButton) callButton.selectEntered.AddListener(OnPress);
        }

        void OnPress(SelectEnterEventArgs a)
        {
            if (cover && !cover.Completed) { EduGuide.Toast("인터폰 덮개를 먼저 여세요."); return; }
            Press();
        }

        /// <summary>호출 버튼 (시험 코드에서도 호출).</summary>
        public void Press()
        {
            if (Calling) return;
            if (buttonCap) StartCoroutine(PushAnim());
            if (Finished) { EduGuide.Toast("이미 기관사와 통화했습니다. 안내에 따라 행동하세요."); return; }
            StartCoroutine(Call());
        }

        IEnumerator PushAnim()
        {
            var p = buttonCap.localPosition;
            buttonCap.localPosition = p + buttonCap.localRotation * Vector3.up * -.006f;
            yield return new WaitForSeconds(.2f);
            buttonCap.localPosition = p;
        }

        IEnumerator Call()
        {
            Calling = true;
            onCallStarted.Invoke();
            if (speaker) speaker.PlayOneShot(EduSound.Ring, .8f);
            EduGuide.Say("(호출 중...)", 1.4f);
            EduGuide.Say(reportLine, lineSeconds);
            foreach (var l in driverLines) EduGuide.Say(l, lineSeconds);
            yield return new WaitForSeconds(1.4f + lineSeconds * (1 + driverLines.Length));
            Calling = false;
            Finished = true;
            onCallFinished.Invoke();
        }
    }
}
