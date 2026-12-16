using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SubwayVR.Scenarios
{
    /// <summary>머리에 붙는 VR용 월드 스페이스 안내 패널 (목표·경고·안내방송 자막·결과).</summary>
    public class ScenarioHUD : MonoBehaviour
    {
        ScenarioManager mgr;
        Text objective, warning, subtitle, center, status;
        Image centerBack, subtitleBack;
        float subtitleUntil;
        static Font font;

        public static ScenarioHUD Create(ScenarioManager mgr)
        {
            var go = new GameObject("Scenario HUD");
            var hud = go.AddComponent<ScenarioHUD>();
            hud.mgr = mgr;
            hud.Build();
            return hud;
        }

        static Font KoreanFont()
        {
            if (font) return font;
            // 프로젝트에 포함된 Noto Sans KR (Quest APK 에서도 한글 표시), 없으면 OS 글꼴
            font = Resources.Load<Font>("Fonts/NotoSansKR");
            if (font) return font;
            try { font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Noto Sans CJK KR", "Noto Sans KR", "Apple SD Gothic Neo", "Arial" }, 42); }
            catch { }
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(1000, 640);
            transform.localScale = Vector3.one * .001f;

            objective = MakeText("Objective", new Vector2(0, 250), new Vector2(940, 110), 30, TextAnchor.UpperLeft, new Color(1, 1, 1, .95f));
            status = MakeText("Status", new Vector2(0, 300), new Vector2(940, 40), 22, TextAnchor.UpperRight, new Color(.8f, .9f, 1, .85f));
            warning = MakeText("Warning", new Vector2(0, 60), new Vector2(900, 80), 34, TextAnchor.MiddleCenter, new Color(1, .35f, .25f));
            subtitleBack = MakePanel("SubtitleBack", new Vector2(0, -240), new Vector2(940, 110), new Color(0, 0, 0, .55f));
            subtitle = MakeText("Subtitle", new Vector2(0, -240), new Vector2(910, 100), 28, TextAnchor.MiddleCenter, new Color(1, .93f, .55f));
            centerBack = MakePanel("CenterBack", Vector2.zero, new Vector2(900, 480), new Color(.03f, .05f, .08f, .86f));
            center = MakeText("Center", Vector2.zero, new Vector2(840, 440), 30, TextAnchor.MiddleCenter, Color.white);
        }

        Text MakeText(string n, Vector2 pos, Vector2 size, int fontSize, TextAnchor anchor, Color col)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var t = go.AddComponent<Text>();
            t.font = KoreanFont();
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = col;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, .8f);
            o.effectDistance = new Vector2(2, -2);
            return t;
        }

        Image MakePanel(string n, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var i = go.AddComponent<Image>();
            i.color = col;
            return i;
        }

        /// <summary>화자 이름을 붙인 자막 (예: 기관사, 소화기 안내).</summary>
        public void ShowSubtitle(string speaker, string line, float seconds)
        {
            subtitle.text = "<b>[" + speaker + "]</b> " + line;
            subtitleUntil = Time.time + seconds;
        }

        public void ShowAnnouncement(string line, float seconds)
        {
            subtitle.text = "<b>[안내방송]</b> " + line;
            subtitleUntil = Time.time + seconds;
        }

        void LateUpdate()
        {
            var head = ScenarioPlayer.Head;
            if (head)
            {
                // 머리 앞 1.1m, 살짝 따라오는 패널
                var target = head.position + head.forward * 1.1f;
                transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * 10);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(transform.position - head.position), Time.deltaTime * 10);
                if ((transform.position - target).sqrMagnitude > 4) transform.position = target;
            }
            if (!mgr) return;
            var d = mgr.definition;
            bool showSub = Time.time < subtitleUntil && mgr.state == ScenarioManager.State.Running;
            subtitle.enabled = subtitleBack.enabled = showSub;

            switch (mgr.state)
            {
                case ScenarioManager.State.Briefing:
                    SetCenter($"<size=40><b>{d?.displayName}</b></size>\n\n{d?.briefing}\n\n<size=22><color=#9fb4c8>잠시 후 시작합니다 (A 버튼 또는 트리거: 바로 시작)</color></size>");
                    objective.text = warning.text = status.text = "";
                    break;
                case ScenarioManager.State.Running:
                    SetCenter(null);
                    objective.text = ObjectiveText(d);
                    warning.text = mgr.Warning ?? "";
                    status.text = $"경과 {Mathf.FloorToInt(mgr.Elapsed / 60):0}:{mgr.Elapsed % 60:00}   연기 노출 {mgr.Exposure:0}%" + (mgr.Crouching ? "   [자세 낮춤]" : "");
                    status.color = mgr.Exposure > 60 ? new Color(1, .5f, .4f) : new Color(.8f, .9f, 1, .85f);
                    break;
                case ScenarioManager.State.Success:
                    objective.text = warning.text = status.text = "";
                    SetCenter($"<size=46><color=#5dff9a><b>{(mgr.AltSuccess ? d?.altSuccessTitle : "대피 성공")}</b></color></size>\n\n소요 시간 {mgr.Elapsed:0}초 · 연기 노출 {mgr.Exposure:0}%\n\n{(mgr.AltSuccess ? d?.altSuccessDebrief : d?.successDebrief)}\n\n<size=22><color=#9fb4c8>A: 다시 하기   B: 다음 시나리오</color></size>");
                    break;
                case ScenarioManager.State.Failed:
                    objective.text = warning.text = status.text = "";
                    SetCenter($"<size=46><color=#ff6a55><b>대피 실패</b></color></size>\n\n{mgr.FailReason}\n\n{d?.failDebrief}\n\n<size=22><color=#9fb4c8>A: 다시 하기   B: 다음 시나리오</color></size>");
                    break;
                default:
                    SetCenter("불러오는 중...");
                    break;
            }
        }

        string ObjectiveText(ScenarioDefinition d)
        {
            if (!d || d.objectives == null || d.objectives.Length == 0) return "";
            var sb = new StringBuilder();
            int cur = mgr.CurrentObjective;
            if (cur < d.objectives.Length && !string.IsNullOrEmpty(d.objectives[cur].branch) && mgr.ChosenBranch == null)
            {
                // 갈림길: 각 갈래의 첫 목표를 함께 보여 주고 고르게 함
                sb.Append("<b>▶ 판단하세요</b>");
                var shown = new System.Collections.Generic.HashSet<string>();
                foreach (var o in d.objectives)
                {
                    if (string.IsNullOrEmpty(o.branch) || !shown.Add(o.branch)) continue;
                    sb.Append("\n<size=24>• <b>").Append(o.title).Append("</b></size>");
                    if (!string.IsNullOrEmpty(o.hint)) sb.Append("\n<size=21><color=#c9d6e2>   ").Append(o.hint).Append("</color></size>");
                }
            }
            else if (cur < d.objectives.Length)
            {
                var o = d.objectives[cur];
                sb.Append("<b>▶ ").Append(o.title).Append("</b>");
                if (o.optional) sb.Append(" <size=22>(선택)</size>");
                if (!string.IsNullOrEmpty(o.hint)) sb.Append("\n<size=23><color=#c9d6e2>").Append(o.hint).Append("</color></size>");
            }
            int count = 0;
            int total = 0;
            for (int i = 0; i < d.objectives.Length; i++)
            {
                if (mgr.IsObjectiveSkipped(i)) continue;
                total++;
                if (mgr.IsObjectiveDone(i)) count++;
            }
            sb.Append($"\n<size=20><color=#8aa0b4>진행 {count}/{total}</color></size>");
            return sb.ToString();
        }

        void SetCenter(string s)
        {
            bool on = !string.IsNullOrEmpty(s);
            center.enabled = centerBack.enabled = on;
            if (on) center.text = s;
        }
    }
}
