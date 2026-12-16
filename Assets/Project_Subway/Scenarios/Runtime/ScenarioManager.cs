using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace SubwayVR.Scenarios
{
    /// <summary>
    /// 시나리오 씬의 진행 관리자.
    /// - 공통 환경 씬(열차+승강장)을 Additive 로 불러온다.
    /// - ScenarioDefinition 값으로 연기(안개)/조명/경보/목표를 적용한다.
    /// - 목표는 ScenarioEvents 이벤트로 완료되고, 안전구역 도착 시 성공.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ScenarioManager : MonoBehaviour
    {
        public enum State { Loading, Briefing, Running, Success, Failed }

        public ScenarioDefinition definition;
        [Tooltip("함께 불러올 공통 환경 씬 경로 (VR 리그가 들어있는 씬으로 바꿔도 됨)")]
        public string environmentScene = "Assets/Project_Subway/Scenes/Subway_Environment_Revision.unity";
        [Tooltip("브리핑 표시 시간(초). 0 이면 바로 시작")] public float briefingSeconds = 6;
        [Tooltip("성공 판정 이벤트")] public string successEvent = ScenarioEvents.ReachedSafeZone;
        [Tooltip("시나리오 순서 (다음 시나리오 이동용, 씬 경로)")]
        public string[] scenarioScenes =
        {
            "Assets/Project_Subway/Scenarios/Scenes/Scenario_01_Smoke.unity",
            "Assets/Project_Subway/Scenarios/Scenes/Scenario_02_SmallFire.unity",
            "Assets/Project_Subway/Scenarios/Scenes/Scenario_03_LargeFire_Tunnel.unity",
        };
        [Tooltip("VR 장비가 없을 때 키보드·마우스 이동 추가 (테스트용)")] public bool desktopFallback = true;

        public static ScenarioManager Instance { get; private set; }
        public static bool Running => Instance && Instance.state == State.Running;

        public State state { get; private set; } = State.Loading;
        public float Elapsed { get; private set; }
        public float Exposure { get; private set; }
        public int CurrentObjective { get; private set; }
        public string Warning { get; private set; }
        public float SmokeAtHead { get; private set; }
        public bool Crouching { get; private set; }

        readonly List<(Light light, float baseIntensity, bool emergency)> envLights = new List<(Light, float, bool)>();
        readonly HashSet<int> done = new HashSet<int>();
        ScenarioHUD hud;
        public ScenarioHUD Hud => hud;
        ScenarioFader fader;
        bool switching;
        ScenarioAudio audioFx;
        float crouchTimer;
        bool powerFailed;
        string failReason;

        void Awake()
        {
            Instance = this;
            ScenarioEvents.Reset();
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            if (Instance == this) Instance = null;
            ScenarioEvents.OnEvent -= OnScenarioEvent;
        }

        IEnumerator Start()
        {
            ScenarioEvents.OnEvent += OnScenarioEvent;
            // 환경이 다 올라올 때까지 화면을 가리고 물리를 멈춘다 (씬 전환 때 떨어지는 현상 방지)
            fader = ScenarioFader.Create();
            Time.timeScale = 0;
            yield return LoadEnvironment();
            yield return null;
            PrepareEnvironment();
            Physics.SyncTransforms();
            float settle = Time.realtimeSinceStartup + .5f;
            while (Time.realtimeSinceStartup < settle) yield return null;
            Time.timeScale = 1;
            fader.FadeTo(0, .8f);
            if (desktopFallback) DesktopFallbackController.InstallIfNeeded();
            hud = ScenarioHUD.Create(this);
            audioFx = ScenarioAudio.Create(transform);
            ApplyAtmosphere(0);

            state = State.Briefing;
            float t = 0;
            while (t < briefingSeconds && !SkipPressed()) { t += Time.deltaTime; yield return null; }
            state = State.Running;
            if (definition && definition.alarm) audioFx.StartAlarm();
            StartCoroutine(Announcements());
        }

        IEnumerator LoadEnvironment()
        {
            if (string.IsNullOrEmpty(environmentScene)) yield break;
            string name = System.IO.Path.GetFileNameWithoutExtension(environmentScene);
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).name == name) yield break;
            AsyncOperation op;
#if UNITY_EDITOR
            op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(environmentScene, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            op = SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive);
#endif
            if (op == null) { Debug.LogError("[SubwayVR] 환경 씬을 불러오지 못했습니다: " + environmentScene); yield break; }
            while (!op.isDone) yield return null;
        }

        void PrepareEnvironment()
        {
            var own = gameObject.scene;
            // 씬 안의 카메라가 여러 개면 (환경 씬 기본 카메라 + VR 리그) VR 쪽을 남김
            var cams = FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.CompareTag("MainCamera")).ToList();
            if (cams.Count > 1 && cams.Any(c => c.transform.parent != null))
                foreach (var c in cams.Where(c => c.transform.parent == null))
                    c.gameObject.SetActive(false);

            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (l.gameObject.scene == own) continue;
                bool emergency = l.GetComponentInParent<EmergencyLightMarker>() || l.name.Contains("Emergency") || l.name.Contains("Exit");
                envLights.Add((l, l.intensity, emergency));
            }
            if (!GetComponent<EscapeFlowLink>()) gameObject.AddComponent<EscapeFlowLink>();
            if (definition && definition.hideInEnvironment != null)
                foreach (var rule in definition.hideInEnvironment)
                    HideRule(rule, own);
            RebindInteractables(own);
        }

        /// <summary>
        /// 시나리오 씬의 소화기·인터폰은 환경(VR 리그)보다 먼저 깨어나 다른 XRInteractionManager 에 등록될 수 있다.
        /// 매니저가 다르면 손이 잡지 못하므로 VR 리그 인터랙터가 쓰는 매니저로 옮긴다.
        /// </summary>
        static void RebindInteractables(Scene own)
        {
            var hand = FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor>(FindObjectsSortMode.None)
                .FirstOrDefault(i => i.interactionManager && i.gameObject.scene != own);
            var target = hand ? hand.interactionManager : null;
            if (!target) return;
            int n = 0;
            foreach (var it in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (it.gameObject.scene == own && it.interactionManager != target) { it.interactionManager = target; n++; }
            if (n > 0) Debug.Log($"[SubwayVR] 시나리오 상호작용 {n}개를 VR 리그 매니저({target.name})에 연결");
        }

        static void HideRule(string rule, Scene own)
        {
            int count = 0;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t.gameObject.scene == own || !HideMatch(rule, t)) continue;
                t.gameObject.SetActive(false);
                count++;
            }
            Debug.Log($"[SubwayVR] 환경 숨김 '{rule}' → {count}개");
        }

        /// <summary>숨김 규칙 "이름|최소z|최대z|최소x|최대x" (렌더러 중심 기준, 뒤 항목은 생략 가능).</summary>
        public static bool HideMatch(string rule, Transform t)
        {
            var p = rule.Split('|');
            if (t.name != p[0].Trim()) return false;
            float F(int i, float def) => p.Length > i ? float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture) : def;
            var r = t.GetComponent<Renderer>();
            var c = r ? r.bounds.center : t.position;
            return c.z >= F(1, float.NegativeInfinity) && c.z <= F(2, float.PositiveInfinity) && c.x >= F(3, float.NegativeInfinity) && c.x <= F(4, float.PositiveInfinity);
        }

        void Update()
        {
            if (state == State.Loading) return;
            HandleDebugKeys();
            HandlePadButtons();
            if (state != State.Running) { ApplyAtmosphere(Elapsed); return; }

            Elapsed += Time.deltaTime;
            ApplyAtmosphere(Elapsed);
            UpdateLights();
            UpdateExposure();
            AdvanceObjectives();

            if (definition && definition.timeLimit > 0 && Elapsed >= definition.timeLimit)
                Fail("제한 시간 안에 대피하지 못했습니다.");
        }

        void ApplyAtmosphere(float elapsed)
        {
            var d = definition;
            if (!d) return;
            float build = d.smokeBuildUpTime;
            foreach (var s in SmokeVolume.All) s.SetBuildUp(state == State.Running ? elapsed : 0, build);

            var head = ScenarioPlayer.HeadPosition;
            float w = 0;
            foreach (var s in SmokeVolume.All) w = Mathf.Max(w, s.Weight(head));
            SmokeAtHead = w;

            float hh = ScenarioPlayer.HeadHeight;
            Crouching = hh < d.crouchHeight;
            float crouchBlend = Mathf.InverseLerp(d.crouchHeight - .25f, d.crouchHeight + .15f, hh); // 0=낮춤 1=서있음
            float dense = Mathf.Lerp(d.crouchedFogDensity, d.standingFogDensity, crouchBlend);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = Mathf.Lerp(d.baseFogDensity, dense, w);
            float light = powerFailed ? Mathf.Lerp(.35f, 1, d.emergencyLightScale) : 1;
            RenderSettings.fogColor = d.fogColor * light;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = d.ambientColor * (powerFailed ? Mathf.Max(.15f, d.emergencyLightScale * 1.6f) : d.normalLightScale);
        }

        void UpdateLights()
        {
            var d = definition;
            if (!d) return;
            if (d.powerFailure && !powerFailed && Elapsed >= d.powerFailureAt)
            {
                powerFailed = true;
                audioFx.PowerDown();
            }
            bool flickerPhase = d.powerFailure && !powerFailed && Elapsed > d.powerFailureAt - 2.5f;
            for (int i = 0; i < envLights.Count; i++)
            {
                var (l, baseI, emergency) = envLights[i];
                if (!l) continue;
                float k = d.normalLightScale;
                if (powerFailed && !emergency) k = d.emergencyLightScale;
                if ((flickerPhase || d.flickerLights) && !emergency)
                {
                    float n = Mathf.PerlinNoise(Time.time * (flickerPhase ? 18 : 6), i * 1.37f);
                    if (n < (flickerPhase ? .45f : .18f)) k *= .15f;
                }
                l.intensity = baseI * k;
            }
        }

        void UpdateExposure()
        {
            var d = definition;
            Warning = null;
            if (Crouching)
            {
                crouchTimer += Time.deltaTime;
                if (crouchTimer > .8f) ScenarioEvents.Raise(ScenarioEvents.Crouched);
            }
            else crouchTimer = 0;

            float rate = 0;
            if (SmokeAtHead > .25f)
            {
                rate += d.exposurePerSecond * SmokeAtHead * (Crouching ? d.crouchExposureFactor : 1);
                if (!Crouching) Warning = "연기가 짙습니다. 자세를 낮추고 코와 입을 막으세요.";
            }
            var head = ScenarioPlayer.HeadPosition;
            foreach (var f in FireHazard.All)
            {
                if (f.IsOut) continue;
                float dist = Vector3.Distance(head, f.transform.position);
                if (dist < f.BurnRadius) { Fail("불에 너무 가까이 접근했습니다."); return; }
                if (dist < f.HeatRadius)
                {
                    rate += 12 * (1 - dist / f.HeatRadius);
                    Warning = "뜨거운 열기! 불에서 멀어지세요.";
                }
            }
            Exposure = Mathf.Clamp(Exposure + rate * Time.deltaTime, 0, 100);
            if (d.failOnFullExposure && Exposure >= 100) Fail("연기와 열에 너무 오래 노출되었습니다.");
        }

        void OnScenarioEvent(string id)
        {
            if (state != State.Running && state != State.Briefing) return;
            if (id == successEvent && state == State.Running) Succeed();
            else if (definition && !string.IsNullOrEmpty(definition.altSuccessEvent) && id == definition.altSuccessEvent && state == State.Running)
            {
                AltSuccess = true;
                Succeed();
            }
            else if (id == "fire_uncontrollable")
                hud.ShowSubtitle("경고", "불이 천장까지 커졌습니다! 소화기로는 끌 수 없습니다. 지금 바로 대피하세요.", 6);
        }

        /// <summary>갈림길에서 정해진 갈래 (없으면 null).</summary>
        public string ChosenBranch { get; private set; }
        public bool AltSuccess { get; private set; }
        readonly HashSet<int> skipped = new HashSet<int>();
        public bool IsObjectiveSkipped(int i) => skipped.Contains(i);

        void AdvanceObjectives()
        {
            var objs = definition ? definition.objectives : null;
            if (objs == null) return;
            // 갈림길: 불이 커지면 진화 갈래는 끝, 아니면 먼저 행동한 갈래로 결정
            //        진화하다가 대피로 바꾸는 것은 언제든 가능 (대피 갈래가 우선)
            string chosen = null;
            bool hasEvac = objs.Any(o => o.branch == "evacuate");
            if (hasEvac && (ScenarioEvents.HasRaised("fire_uncontrollable") || objs.Any(o => o.branch == "evacuate" && ScenarioEvents.HasRaised(o.eventId))))
                chosen = "evacuate";
            else
                foreach (var o in objs)
                    if (!string.IsNullOrEmpty(o.branch) && ScenarioEvents.HasRaised(o.eventId)) { chosen = o.branch; break; }
            if (chosen != ChosenBranch)
            {
                ChosenBranch = chosen;
                foreach (var i in skipped) done.Remove(i);
                skipped.Clear();
                if (chosen != null)
                    for (int i = 0; i < objs.Length; i++)
                        if (!string.IsNullOrEmpty(objs[i].branch) && objs[i].branch != chosen) { done.Add(i); skipped.Add(i); }
            }
            for (int i = 0; i < objs.Length; i++)
                if (!done.Contains(i) && ScenarioEvents.HasRaised(objs[i].eventId))
                {
                    done.Add(i);
                    // 앞선 선택 목표는 건너뜀 처리
                    for (int j = 0; j < i; j++) if (objs[j].optional) done.Add(j);
                    audioFx.Ding();
                }
            CurrentObjective = 0;
            while (CurrentObjective < objs.Length && done.Contains(CurrentObjective)) CurrentObjective++;
        }

        public bool IsObjectiveDone(int i) => done.Contains(i);

        IEnumerator Announcements()
        {
            var lines = definition ? definition.announcements : null;
            if (lines == null) yield break;
            foreach (var line in lines)
            {
                if (state != State.Running) yield break;
                audioFx.Chime();
                hud.ShowAnnouncement(line, definition.announcementInterval - 1);
                yield return new WaitForSeconds(definition.announcementInterval);
            }
        }

        public void Succeed()
        {
            if (state != State.Running) return;
            state = State.Success;
            resultTime = Time.time;
            audioFx.StopAlarm();
            audioFx.Ding();
            Debug.Log($"[SubwayVR] 시나리오 성공 {Elapsed:F1}s, 노출 {Exposure:F0}");
        }

        public void Fail(string reason)
        {
            if (state != State.Running) return;
            failReason = reason;
            state = State.Failed;
            resultTime = Time.time;
            audioFx.StopAlarm();
            Debug.Log("[SubwayVR] 시나리오 실패: " + reason);
        }

        public string FailReason => failReason;

        public void Restart() => LoadScenarioScene(gameObject.scene.path);

        public void LoadScenario(int index)
        {
            if (index >= 0 && index < scenarioScenes.Length) LoadScenarioScene(scenarioScenes[index]);
        }

        public void NextScenario()
        {
            int i = System.Array.IndexOf(scenarioScenes, gameObject.scene.path);
            LoadScenario((i + 1) % scenarioScenes.Length);
        }

        void LoadScenarioScene(string path)
        {
            if (switching) return;
            switching = true;
            StartCoroutine(SwitchScene(path));
        }

        IEnumerator SwitchScene(string path)
        {
            if (audioFx) audioFx.StopAlarm();
            if (fader)
            {
                fader.FadeTo(1, .35f);
                float until = Time.realtimeSinceStartup + .4f;
                while (Time.realtimeSinceStartup < until) yield return null;
            }
            Time.timeScale = 0;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(System.IO.Path.GetFileNameWithoutExtension(path), LoadSceneMode.Single);
#endif
        }

        // ---------- 퀘스트 컨트롤러 버튼 (키보드 없이 진행) ----------
        // A(오른손 주 버튼) 또는 트리거: 브리핑 건너뛰기 / 결과 화면에서 다시 하기
        // B(오른손 보조 버튼): 결과 화면에서 다음 시나리오
        static InputAction padA, padB, padTrigger;
        static void EnsurePadActions()
        {
            if (padA != null) return;
            padA = new InputAction("ScenarioA", InputActionType.Button);
            padA.AddBinding("<XRController>{RightHand}/primaryButton");
            padA.AddBinding("<XRController>{LeftHand}/primaryButton");
            padB = new InputAction("ScenarioB", InputActionType.Button);
            padB.AddBinding("<XRController>{RightHand}/secondaryButton");
            padB.AddBinding("<XRController>{LeftHand}/secondaryButton");
            padTrigger = new InputAction("ScenarioTrigger", InputActionType.Button);
            padTrigger.AddBinding("<XRController>{RightHand}/triggerPressed");
            padTrigger.AddBinding("<XRController>{LeftHand}/triggerPressed");
            padA.Enable(); padB.Enable(); padTrigger.Enable();
        }

        void HandlePadButtons()
        {
            EnsurePadActions();
            if (switching) return;
            if (state == State.Success || state == State.Failed)
            {
                // 결과가 뜬 직후 실수로 눌리지 않도록 1초 대기
                if (Time.time - resultTime < 1) return;
                if (padA.WasPressedThisFrame()) Restart();
                else if (padB.WasPressedThisFrame()) NextScenario();
            }
        }
        float resultTime;

        bool SkipPressed()
        {
            EnsurePadActions();
            if (padA.WasPressedThisFrame() || padTrigger.WasPressedThisFrame()) return true;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return true;
#endif
            return false;
        }

        void HandleDebugKeys()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return;
            if (k.rKey.wasPressedThisFrame) Restart();
            if (k.nKey.wasPressedThisFrame) NextScenario();
            if (k.digit1Key.wasPressedThisFrame) LoadScenario(0);
            if (k.digit2Key.wasPressedThisFrame) LoadScenario(1);
            if (k.digit3Key.wasPressedThisFrame) LoadScenario(2);
            // 테스트: F 를 누르고 있으면 가까운 불에 소화기 분사 (소화기 상호작용 연결 전 임시)
            if (k.fKey.isPressed && state == State.Running)
            {
                var head = ScenarioPlayer.HeadPosition;
                var f = FireHazard.All.Where(x => !x.IsOut && x.extinguishable).OrderBy(x => Vector3.Distance(x.transform.position, head)).FirstOrDefault();
                if (f && Vector3.Distance(f.transform.position, head) < 4) f.ApplyExtinguisher(Time.deltaTime);
            }
            // 테스트: E 를 누르면 다음 목표 이벤트를 강제로 발생
            if (k.eKey.wasPressedThisFrame && state == State.Running && definition && CurrentObjective < definition.objectives.Length)
                ScenarioEvents.Raise(definition.objectives[CurrentObjective].eventId);
#endif
        }
    }
}
