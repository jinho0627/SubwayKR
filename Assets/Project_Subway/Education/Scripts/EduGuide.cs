using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SubwayEdu
{
    /// <summary>
    /// 자막·안내 화면 (2장 Canvas·Text·Button 활용).
    /// 머리를 천천히 따라오는 월드 공간 Canvas 하나에 다음을 표시한다.
    ///  - 상황 설명 / 현재 목표 한 줄 / 가까운 장치 이름과 조작법 / 짧은 알림 / 대화 자막 / 체크리스트 / 완료 패널
    /// 같은 알림은 짧은 시간 안에 반복 표시하지 않는다.
    /// </summary>
    public class EduGuide : MonoBehaviour
    {
        public static EduGuide Instance { get; private set; }

        [Header("UI 참조 (빌더가 연결)")]
        public Transform head;              // XR 카메라
        public Transform followRoot;        // 머리를 따라오는 Canvas 루트
        public TMPro.TMP_Text situationText;
        public TMPro.TMP_Text objectiveText;
        public TMPro.TMP_Text hintText;
        public TMPro.TMP_Text toastText;
        public TMPro.TMP_Text subtitleText;
        public TMPro.TMP_Text checklistText;
        public GameObject checklistPanel;
        public GameObject resultPanel;
        public TMPro.TMP_Text resultTitle;
        public TMPro.TMP_Text resultBody;

        [Header("따라오기")]
        public float distance = 1.6f;
        public float heightOffset = -0.15f;
        [Tooltip("정면에서 이 각도 이상 벗어나면 다시 앞쪽으로 옮긴다")]
        public float recenterAngle = 32f;
        public float followSpeed = 2.5f;

        [Header("알림")]
        public AudioSource uiAudio;

        readonly Dictionary<object, string> hints = new Dictionary<object, string>();
        object lastHintSource;
        float toastUntil, subtitleUntil;
        string lastToast; float lastToastTime;
        Vector3 targetPos; bool placed;
        readonly Queue<(string, float)> subtitleQueue = new Queue<(string, float)>();
        Coroutine subtitleRoutine;

        TMPro.TMP_Text[] texts; Image[] backs;

        void Awake()
        {
            Instance = this;
            texts = new[] { situationText, objectiveText, hintText, toastText, subtitleText };
            backs = new Image[texts.Length];
            for (int i = 0; i < texts.Length; i++) if (texts[i] && texts[i].transform.parent) backs[i] = texts[i].transform.parent.GetComponent<Image>();
            if (resultPanel) resultPanel.SetActive(false);
            if (toastText) toastText.text = "";
            if (subtitleText) subtitleText.text = "";
            if (hintText) hintText.text = "";
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void LateUpdate()
        {
            if (head && followRoot)
            {
                var flat = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                if (flat.sqrMagnitude < 1e-4f) flat = head.up;
                flat.Normalize();
                var desired = head.position + flat * distance + Vector3.up * heightOffset;
                var toRoot = Vector3.ProjectOnPlane(followRoot.position - head.position, Vector3.up);
                if (!placed || Vector3.Angle(flat, toRoot) > recenterAngle || Mathf.Abs(toRoot.magnitude - distance) > .5f)
                    targetPos = desired;
                targetPos.y = head.position.y + heightOffset;
                if (!placed) { followRoot.position = targetPos; placed = true; }
                followRoot.position = Vector3.Lerp(followRoot.position, targetPos, 1 - Mathf.Exp(-followSpeed * Time.deltaTime));
                var look = followRoot.position - head.position; look.y = 0;
                if (look.sqrMagnitude > 1e-4f) followRoot.rotation = Quaternion.LookRotation(look);
            }
            if (toastText && toastText.text != "" && Time.time > toastUntil) toastText.text = "";
            // 글이 없는 칸은 배경도 숨겨 시야를 가리지 않게 한다
            for (int i = 0; i < texts.Length; i++)
                if (backs[i]) backs[i].enabled = texts[i] && !string.IsNullOrEmpty(texts[i].text);
        }

        /// <summary>씬마다 필요한 창만 보이게 숨긴다. true = 숨김.</summary>
        public static void HidePanels(bool situation, bool objective, bool hint, bool subtitle, bool checklist)
        {
            var g = Instance; if (!g) return;
            void Hide(TMPro.TMP_Text t) { if (t) (t.transform.parent && t.transform.parent.GetComponent<Image>() ? t.transform.parent.gameObject : t.gameObject).SetActive(false); }
            if (situation) Hide(g.situationText);
            if (objective) Hide(g.objectiveText);
            if (hint) Hide(g.hintText);
            if (subtitle) Hide(g.subtitleText);
            if (checklist) { g.hideChecklist = true; if (g.checklistPanel) g.checklistPanel.SetActive(false); }
        }
        bool hideChecklist;
        public static void Situation(string s) { if (Instance && Instance.situationText) Instance.situationText.text = s; }
        public static void Objective(string s) { if (Instance && Instance.objectiveText) Instance.objectiveText.text = s; }

        /// <summary>짧은 알림. 같은 문장은 4초 안에 다시 띄우지 않는다.</summary>
        public static string LastToast => Instance ? Instance.lastToast : "";

        public static void Toast(string s, float seconds = 3.5f)
        {
            var g = Instance;
            if (!g || !g.toastText || string.IsNullOrEmpty(s)) return;
            if (s == g.lastToast && Time.time - g.lastToastTime < 4f) return;
            g.lastToast = s; g.lastToastTime = Time.time;
            g.toastText.text = s;
            g.toastUntil = Time.time + seconds;
            if (g.uiAudio) g.uiAudio.PlayOneShot(EduSound.Click, .5f);
            Debug.Log("[EDU] " + s);
        }

        /// <summary>가까운 장치 안내. 손(source)마다 하나씩 보관하고 가장 최근 것을 보여준다.</summary>
        public static void Hint(object source, string s)
        {
            var g = Instance; if (!g) return;
            if (string.IsNullOrEmpty(s)) g.hints.Remove(source); else { g.hints[source] = s; g.lastHintSource = source; }
            g.RefreshHint();
        }

        void RefreshHint()
        {
            if (!hintText) return;
            if (lastHintSource != null && hints.TryGetValue(lastHintSource, out var s)) { hintText.text = s; return; }
            foreach (var kv in hints) { hintText.text = kv.Value; return; }
            hintText.text = "";
        }

        /// <summary>인터폰 대화처럼 순서대로 이어지는 자막.</summary>
        public static void Say(string line, float seconds)
        {
            var g = Instance; if (!g) return;
            g.subtitleQueue.Enqueue((line, seconds));
            if (g.subtitleRoutine == null) g.subtitleRoutine = g.StartCoroutine(g.PlaySubtitles());
        }

        public static bool Speaking => Instance && Instance.subtitleRoutine != null;

        IEnumerator PlaySubtitles()
        {
            while (subtitleQueue.Count > 0)
            {
                var (line, sec) = subtitleQueue.Dequeue();
                if (subtitleText) subtitleText.text = line;
                Debug.Log("[EDU] 자막: " + line);
                yield return new WaitForSeconds(sec);
            }
            if (subtitleText) subtitleText.text = "";
            subtitleRoutine = null;
        }

        public static void Checklist(string text)
        {
            var g = Instance; if (!g || !g.checklistText) return;
            g.checklistText.text = text;
            if (g.checklistPanel) g.checklistPanel.SetActive(!g.hideChecklist && !string.IsNullOrEmpty(text));
        }

        public static void ShowResult(string title, string body)
        {
            var g = Instance; if (!g || !g.resultPanel) return;
            g.resultTitle.text = title;
            g.resultBody.text = body;
            g.resultPanel.SetActive(true);
            g.placed = false; // 정면으로 다시 배치
        }

        /// <summary>결과 패널의 버튼 하나를 켜고 끈다 (연습 완료 전 '훈련 시작' 버튼 비활성화 등).</summary>
        public static void SetButton(Button b, bool on) { if (b) b.interactable = on; }
    }
}
