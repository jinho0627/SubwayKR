using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubwayVR
{
    /// <summary>
    /// 기본 탈출 흐름을 단계별로 진행시키고, 머리 앞에 안내 문구와 목표 위치 표시를 띄운다.
    /// 열차 내부 시작 → 비상개방장치 찾기 → 덮개 열기 → 손잡이 돌리기 → 열차문 열기 → 스크린도어 열기
    /// → 승강장 이동 → 비상조명등함 열기 → 조명등 꺼내기 → 켜기 → 출구 계단 위 도착
    /// 에디터 테스트용 키: F6 = 현재 단계 강제 진행, F7 = 다시 시작 (XR 시뮬레이터 조작키와 겹치지 않게 F키 사용)
    /// </summary>
    public class EscapeFlowManager : MonoBehaviour
    {
        public enum Step
        {
            FindDevice, TurnHandle, OpenTrainDoor, OpenScreenDoor, ExitToPlatform,
            OpenLampCabinet, TakeLamp, SwitchOnLamp, FollowExit, Escaped
        }

        [Header("장면 연결 (Tools > SubwayVR > 탈출 흐름 셋업 이 자동으로 채움)")]
        public List<EmergencyDoorDevice> devices = new List<EmergencyDoorDevice>();
        [Tooltip("doorIndex 순서와 같은 순서의 스크린도어")]
        public List<SlidingDoor> screenDoors = new List<SlidingDoor>();
        public EscapeZone platformZone;
        public PivotGrabInteractable lampCabinetPanel;
        public List<EmergencyLamp> lamps = new List<EmergencyLamp>();
        public EscapeZone exitZone;
        public Transform exitGuideTarget;

        [Header("옵션")]
        [Tooltip("머리 앞 안내 패널 표시 (시나리오 쪽에서 자체 HUD를 쓸 때 끔)")]
        public bool showHud = true;
        [Tooltip("목표 위치 위에 노란 표시 구슬 표시")]
        public bool showMarker = true;
        [Tooltip("손잡이를 돌리면 열차문이 스스로 끝까지 열림 (끄면 손으로 밀어서 열어야 함)")]
        public bool autoOpenTrainDoor = false;
        [Tooltip("열차문이 열리면 스크린도어도 자동으로 열림 (끄면 손으로 밀어서 열어야 함)")]
        public bool autoOpenScreenDoor = false;

        public UnityEvent<Step> onStepChanged = new UnityEvent<Step>();
        public UnityEvent onEscaped = new UnityEvent();

        public Step Current { get; private set; }
        public float ElapsedTime => (finished ? finishTime : Time.time) - startTime;

        EmergencyDoorDevice chosen;
        float startTime, finishTime;
        bool finished;
        Text hudText, hudStep;
        Transform hud, marker, head;
        readonly List<string> log = new List<string>();

        static readonly Dictionary<Step, string> Guide = new Dictionary<Step, string>
        {
            { Step.FindDevice,     "열차가 역에 멈췄지만 출입문이 열리지 않습니다.\n승강장 쪽 출입문 옆의 비상개방장치를 찾아 덮개를 여세요.\n(문 옆 좌석 아래 하부 콕크 또는 문 옆 벽의 상부 핸들, 둘 중 하나)" },
            { Step.TurnHandle,     "덮개 안의 손잡이를 잡고 돌리세요.\n출입문의 공기가 빠지면서 잠금이 풀립니다." },
            { Step.OpenTrainDoor,  "출입문 틈을 잡고 양옆으로 밀어서 여세요." },
            { Step.OpenScreenDoor, "스크린도어를 잡고 옆으로 밀어서 여세요." },
            { Step.ExitToPlatform, "승강장으로 이동하세요." },
            { Step.OpenLampCabinet,"맞은편 벽의 '휴대용 비상조명등' 함을 찾아\n앞쪽 덮개를 들어 올리세요." },
            { Step.TakeLamp,       "비상조명등을 하나 잡아서 꺼내세요." },
            { Step.SwitchOnLamp,   "조명등을 쥔 채로 트리거를 당겨 불을 켜세요." },
            { Step.FollowExit,     "'나가는 곳' 출구 표지를 따라 계단 위로 대피하세요." },
            { Step.Escaped,        "대피 성공!" },
        };

        void Start()
        {
            startTime = Time.time;
            BuildHud();
            foreach (var d in devices)
            {
                var dev = d;
                dev.cover.onCompleted.AddListener(() => OnCoverOpened(dev));
                dev.handle.onCompleted.AddListener(() => OnHandleTurned(dev));
            }
            for (int i = 0; i < screenDoors.Count; i++)
            {
                var psd = screenDoors[i];
                psd.onOpened.AddListener(() => { if (Current == Step.OpenScreenDoor) Advance(Step.ExitToPlatform); });
            }
            if (lampCabinetPanel) lampCabinetPanel.onCompleted.AddListener(() => { if (Current <= Step.OpenLampCabinet && Current >= Step.ExitToPlatform) Advance(Step.TakeLamp); });
            foreach (var l in lamps)
            {
                var lamp = l;
                lamp.cabinetPanel = lampCabinetPanel;
                lamp.onTaken.AddListener(() => { if (Current == Step.TakeLamp) Advance(lamp.IsOn ? Step.FollowExit : Step.SwitchOnLamp); });
                lamp.onSwitchedOn.AddListener(() => { if (Current == Step.SwitchOnLamp || Current == Step.TakeLamp) Advance(Step.FollowExit); });
            }
            Advance(Step.FindDevice);
        }

        bool AnyScreenDoorOpen() => screenDoors.Any(p => p && p.IsOpen);

        void OnCoverOpened(EmergencyDoorDevice d)
        {
            if (Current != Step.FindDevice) return;
            chosen = d;
            Record($"{d.DisplayName} 덮개 열기 (출입문 {d.doorIndex + 1})");
            Advance(Step.TurnHandle);
        }

        void OnHandleTurned(EmergencyDoorDevice d)
        {
            if (Current > Step.TurnHandle) return;
            chosen = d;
            Record($"{d.DisplayName} 손잡이 돌리기");
            var door = d.trainDoor;
            door.onOpened.AddListener(() => OnTrainDoorOpened(d));
            if (autoOpenTrainDoor) door.OpenFully();
            Advance(Step.OpenTrainDoor);
        }

        void OnTrainDoorOpened(EmergencyDoorDevice d)
        {
            if (Current != Step.OpenTrainDoor) return;
            Record("열차 출입문 개방");
            var psd = d.doorIndex < screenDoors.Count ? screenDoors[d.doorIndex] : null;
            if (psd)
            {
                psd.Unlock();
                if (autoOpenScreenDoor) psd.OpenFully();
            }
            Advance(Step.OpenScreenDoor);
        }

        void Advance(Step s)
        {
            if (s != Step.FindDevice && s <= Current) return;
            if (s == Step.ExitToPlatform) Record("스크린도어 개방");
            if (s == Step.OpenLampCabinet) Record("승강장 도착");
            if (s == Step.TakeLamp) Record("비상조명등함 열기");
            if (s == Step.SwitchOnLamp || (s == Step.FollowExit && Current == Step.TakeLamp)) Record("비상조명등 꺼내기");
            if (s == Step.FollowExit) Record("비상조명등 켜기");
            Current = s;
            Debug.Log("[SubwayVR] 단계: " + s);
            UpdateHud();
            onStepChanged.Invoke(s);
        }

        void Finish()
        {
            Record("출구 계단 위 도착");
            finished = true;
            finishTime = Time.time;
            Current = Step.Escaped;
            UpdateHud();
            onStepChanged.Invoke(Step.Escaped);
            onEscaped.Invoke();
        }

        void Record(string s)
        {
            log.Add($"{ElapsedTime:0}초  {s}");
            Debug.Log("[SubwayVR] " + s);
        }

        // ---------- 목표 위치 ----------
        IEnumerable<Transform> Targets()
        {
            switch (Current)
            {
                case Step.FindDevice: return devices.Select(d => d.cover.transform);
                case Step.TurnHandle: return new[] { chosen.handle.transform };
                case Step.OpenTrainDoor: return new[] { chosen.trainDoor.transform };
                case Step.OpenScreenDoor: return chosen.doorIndex < screenDoors.Count ? new[] { screenDoors[chosen.doorIndex].transform } : new Transform[0];
                case Step.ExitToPlatform: return new[] { platformZone.transform };
                case Step.OpenLampCabinet: return new[] { lampCabinetPanel.transform };
                case Step.TakeLamp: return lamps.Select(l => l.transform);
                case Step.FollowExit: return exitGuideTarget ? new[] { exitGuideTarget } : new Transform[0];
            }
            return new Transform[0];
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f6Key.wasPressedThisFrame) DebugSkip();
                if (kb.f7Key.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            if (head)
            {
                // 영역 도착은 매 프레임 위치로 판정 (순서가 앞서 들어가 있어도 단계가 되면 바로 인정)
                if (Current == Step.ExitToPlatform && platformZone && platformZone.Contains(head.position)) Advance(Step.OpenLampCabinet);
                if (Current == Step.FollowExit && exitZone && exitZone.Contains(head.position)) Finish();
            }
            if (hud) hud.gameObject.SetActive(showHud);
            FollowHead();
            UpdateMarker();
        }

        /// <summary>헤드셋 없이 흐름을 확인할 때 쓰는 단계 강제 진행.</summary>
        public void DebugSkip()
        {
            switch (Current)
            {
                case Step.FindDevice: devices[0].cover.ForceComplete(); break;
                case Step.TurnHandle: chosen.handle.ForceComplete(); break;
                case Step.OpenTrainDoor: chosen.trainDoor.OpenFully(); break;
                case Step.OpenScreenDoor: screenDoors[chosen.doorIndex].OpenFully(); break;
                case Step.ExitToPlatform: Advance(Step.OpenLampCabinet); break;
                case Step.OpenLampCabinet: lampCabinetPanel.ForceComplete(); break;
                case Step.TakeLamp: Advance(Step.SwitchOnLamp); break;
                case Step.SwitchOnLamp: lamps[0].SetLight(true); break;
                case Step.FollowExit: Finish(); break;
            }
        }

        // ---------- 안내 UI ----------
        void BuildHud()
        {
            var cam = Camera.main;
            head = cam ? cam.transform : null;
            var go = new GameObject("Guide HUD", typeof(Canvas), typeof(CanvasScaler));
            hud = go.transform;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            var rt = (RectTransform)hud;
            rt.sizeDelta = new Vector2(900, 330);
            rt.localScale = Vector3.one * .0012f;
            var bg = new GameObject("Background", typeof(Image)).GetComponent<Image>();
            bg.transform.SetParent(hud, false);
            bg.color = new Color(0, 0, 0, .65f);
            Stretch(bg.rectTransform);
            hudStep = MakeText("Step", 34, new Color(1f, .78f, .2f), TextAnchor.UpperLeft, new Vector2(30, -18));
            hudText = MakeText("Text", 40, Color.white, TextAnchor.MiddleLeft, new Vector2(30, -30));

            marker = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            marker.name = "Guide Marker";
            Destroy(marker.GetComponent<Collider>());
            marker.localScale = Vector3.one * .06f;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
            mat.color = new Color(1f, .85f, .1f);
            marker.GetComponent<Renderer>().material = mat;
        }

        static Font koreanFont;
        /// <summary>프로젝트에 포함한 Noto Sans KR (VR/Resources/Fonts). Quest APK에서도 한글이 깨지지 않음.</summary>
        public static Font KoreanFont
        {
            get
            {
                if (!koreanFont) koreanFont = Resources.Load<Font>("Fonts/NotoSansKR");
                if (!koreanFont) koreanFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return koreanFont;
            }
        }

        Text MakeText(string name, int size, Color color, TextAnchor anchor, Vector2 offset)
        {
            var t = new GameObject(name, typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(hud, false);
            t.font = KoreanFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(offset.x, 20);
            t.rectTransform.offsetMax = new Vector2(-30, offset.y);
            return t;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        void UpdateHud()
        {
            if (!hudText) return;
            int n = (int)Current + 1, total = (int)Step.Escaped;
            if (Current == Step.Escaped)
            {
                hudStep.text = $"대피 성공  ·  소요 시간 {ElapsedTime:0}초";
                hudText.text = string.Join("\n", log.Skip(System.Math.Max(0, log.Count - 6)));
                hudText.fontSize = 30;
            }
            else
            {
                hudStep.text = $"단계 {n} / {total}";
                hudText.text = Guide[Current];
            }
        }

        void FollowHead()
        {
            if (!head) { var cam = Camera.main; if (!cam) return; head = cam.transform; }
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < .01f) fwd = head.up;
            var target = head.position + fwd * 1.5f + Vector3.down * .12f;
            hud.position = Vector3.Lerp(hud.position, target, 1 - Mathf.Exp(-3f * Time.deltaTime));
            hud.rotation = Quaternion.Slerp(hud.rotation, Quaternion.LookRotation(hud.position - head.position), 1 - Mathf.Exp(-5f * Time.deltaTime));
        }

        void UpdateMarker()
        {
            if (!marker) return;
            Transform best = null;
            float bestD = float.MaxValue;
            foreach (var t in Targets())
            {
                if (!t) continue;
                float d = head ? (t.position - head.position).sqrMagnitude : 0;
                if (d < bestD) { bestD = d; best = t; }
            }
            marker.gameObject.SetActive(best != null && showMarker);
            if (!best) return;
            var r = best.GetComponentInChildren<Renderer>();
            var top = r ? r.bounds.center + Vector3.up * (r.bounds.extents.y + .12f) : best.position + Vector3.up * .25f;
            marker.position = top + Vector3.up * Mathf.Sin(Time.time * 4f) * .03f;
        }
    }
}
