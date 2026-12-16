using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SubwayVR.Scenarios
{
    /// <summary>
    /// 열차 객실 비상인터폰. 호출 버튼을 손으로 누르면(그립/선택 또는 트리거) 호출음 → 기관사 연결 → 신고 접수.
    /// 연결되면 ScenarioEvents.IntercomCalled 를 올린다. PC 테스트: 가까이에서 T.
    /// </summary>
    public class IntercomCall : MonoBehaviour
    {
        public XRSimpleInteractable callButton;
        public Transform buttonVisual;
        [Tooltip("통화 중 빛나는 부분 (표시창 등)")] public Renderer indicator;
        public Color indicatorColor = new Color(1f, .25f, .15f);
        [Tooltip("이 차량의 위치 안내 (예: 3번째 칸 뒤쪽)")] public string carLabel = "객실";

        [Header("자동 신고 문구 (상황을 보고 화재/연기를 골라 자동으로 말함)")]
        public string driverAnswer = "네, 기관사입니다. 무슨 일입니까?";
        [TextArea] public string fireReport = "객실에 불이 났어요! 이 칸 끝 좌석 쪽입니다.";
        [TextArea] public string fireReply = "화재 신고 확인했습니다. 관제센터와 119에 알리겠습니다. 불이 작으면 소화기로 끄시고, 어려우면 불 반대쪽으로 피하세요.";
        [TextArea] public string smokeReport = "객실에 연기가 차고 있어요! 앞이 잘 안 보입니다.";
        [TextArea] public string smokeReply = "연기 신고 확인했습니다. 관제센터에 알리겠습니다. 자세를 낮추고 코와 입을 막은 채 안내에 따라 대피하세요.";

        /// <summary>지금 상황이 화재인지 (꺼지지 않은 불이 있으면 화재, 아니면 연기).</summary>
        public static bool FireSituation()
        {
            foreach (var f in FireHazard.All) if (f && !f.IsOut) return true;
            return false;
        }

        public enum CallState { Idle, Ringing, Connected, Done }
        public CallState State { get; private set; }

        AudioSource src;
        Vector3 buttonRest;
        Material indicatorMat;

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 1;
            src.minDistance = .6f;
            src.maxDistance = 10;
            src.playOnAwake = false;
            if (buttonVisual) buttonRest = buttonVisual.localPosition;
            if (indicator) indicatorMat = indicator.material;
            if (callButton)
            {
                callButton.selectEntered.AddListener(_ => Press());
                callButton.activated.AddListener(_ => Press());
            }
        }

        public void Press()
        {
            StartCoroutine(PushAnim());
            if (State != CallState.Idle) return;
            StartCoroutine(Call());
        }

        IEnumerator PushAnim()
        {
            if (!buttonVisual) yield break;
            // 버튼 앞면 = 인터폰 앞(-Z) 방향이므로 +Z 로 들어간다
            buttonVisual.localPosition = buttonRest + new Vector3(0, 0, .004f);
            yield return new WaitForSeconds(.25f);
            buttonVisual.localPosition = buttonRest;
        }

        IEnumerator Call()
        {
            State = CallState.Ringing;
            Say("비상인터폰", "호출 중… 기관사와 연결하고 있습니다.", 3);
            for (int i = 0; i < 2; i++)
            {
                src.PlayOneShot(Tone(), .7f);
                Glow(true);
                yield return new WaitForSeconds(.9f);
                Glow(false);
                yield return new WaitForSeconds(.5f);
            }
            State = CallState.Connected;
            Glow(true);
            src.PlayOneShot(Click(), .6f);
            Say("기관사", driverAnswer, 2.8f);
            yield return new WaitForSeconds(2.6f);
            // 신고 내용은 상황에 맞춰 자동으로
            bool fire = FireSituation();
            Say("나 (신고)", fire ? fireReport : smokeReport, 3.2f);
            ScenarioEvents.Raise(ScenarioEvents.IntercomCalled);
            ScenarioEvents.Raise(fire ? "intercom_report_fire" : "intercom_report_smoke");
            yield return new WaitForSeconds(3.2f);
            Say("기관사", fire ? fireReply : smokeReply, 7f);
            yield return new WaitForSeconds(6.5f);
            State = CallState.Done;
            Glow(false);
        }

        void Glow(bool on)
        {
            if (!indicatorMat) return;
            indicatorMat.EnableKeyword("_EMISSION");
            indicatorMat.SetColor("_EmissionColor", on ? indicatorColor * 3 : Color.black);
        }

        static void Say(string who, string line, float seconds)
        {
            var hud = ScenarioManager.Instance ? ScenarioManager.Instance.Hud : null;
            if (hud) hud.ShowSubtitle(who, line, seconds);
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (!DesktopFallbackController.Active || Keyboard.current == null || !Camera.main) return;
            if (Keyboard.current.tKey.wasPressedThisFrame && Vector3.Distance(Camera.main.transform.position, transform.position) < 2f)
                Press();
#endif
        }

        static AudioClip tone, click;
        static AudioClip Tone()
        {
            if (tone) return tone;
            const int rate = 44100;
            var d = new float[(int)(rate * .8f)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)rate;
                d[i] = (Mathf.Sin(2 * Mathf.PI * 440 * t) + Mathf.Sin(2 * Mathf.PI * 480 * t)) * .22f * Mathf.Clamp01((.8f - t) * 20);
            }
            tone = AudioClip.Create("IntercomRing", d.Length, 1, rate, false);
            tone.SetData(d, 0);
            return tone;
        }
        static AudioClip Click()
        {
            if (click) return click;
            const int rate = 44100;
            var d = new float[rate / 10];
            var rnd = new System.Random(3);
            for (int i = 0; i < d.Length; i++) d[i] = (float)(rnd.NextDouble() * 2 - 1) * Mathf.Exp(-i / 300f) * .5f;
            click = AudioClip.Create("IntercomClick", d.Length, 1, rate, false);
            click.SetData(d, 0);
            return click;
        }
    }
}
