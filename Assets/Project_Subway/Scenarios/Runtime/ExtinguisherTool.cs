using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SubwayVR.Scenarios
{
    /// <summary>
    /// 분말소화기 (VR).
    /// 1) 몸통(손잡이)을 잡아 꺼낸다  2) 다른 손으로 노란 안전핀을 잡아 뽑는다
    /// 3) 노즐을 다른 손으로 잡으면 그 손 방향으로, 아니면 들고 있는 손 방향으로 조준
    /// 4) 트리거(Activate)를 누르고 있는 동안 레버가 눌리며 분사 → 원뿔 안의 FireHazard 를 끈다.
    /// 핀을 뽑지 않고 레버를 당기면 분사되지 않는다.
    /// PC 테스트(VR 장비 없음): G 집기/내려놓기, P 핀 뽑기, 마우스 왼쪽 버튼 분사.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class ExtinguisherTool : MonoBehaviour
    {
        [Header("부품")]
        public Transform safetyPin;
        public XRSimpleInteractable pinHandle;
        public Transform lever;
        public Vector3 leverAxis = Vector3.forward;
        public float leverPressAngle = -12;
        public Transform nozzle;
        public XRSimpleInteractable nozzleHandle;
        public Material powderMaterial;

        [Header("성능")]
        [Tooltip("총 분사 가능 시간(초). 3.3kg 분말소화기 ≈ 12~15초")] public float capacity = 14;
        public float range = 4.5f;
        public float coneAngle = 16;
        [Tooltip("초당 소화량 (FireHazard.toughness 와 같은 단위)")] public float power = .45f;

        // 자동 테스트용 (평소에는 쓰지 않음)
        [HideInInspector] public bool forceTrigger;
        [HideInInspector] public Transform aimOverride;

        public bool PinPulled { get; private set; }
        public bool Spraying { get; private set; }
        public float Remaining => remaining;
        public static ExtinguisherTool Held { get; private set; }

        XRGrabInteractable grab;
        Rigidbody body;
        ParticleSystem spray;
        AudioSource hiss;
        Transform sprayOrigin;
        Quaternion leverRest;
        Vector3 nozzleRestPos;
        Quaternion nozzleRestRot;
        Transform nozzleParent;
        IXRSelectInteractor nozzleHand;
        bool triggerHeld, taken, desktopHeld, warned, bigFireWarned;
        float remaining;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            remaining = capacity;
            if (lever) leverRest = lever.localRotation;
            if (nozzle) { nozzleParent = nozzle.parent; nozzleRestPos = nozzle.localPosition; nozzleRestRot = nozzle.localRotation; }

            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(_ => { if (!grab.isSelected) { triggerHeld = false; if (Held == this) Held = null; } });
            grab.activated.AddListener(_ => triggerHeld = true);
            grab.deactivated.AddListener(_ => triggerHeld = false);
            if (pinHandle) pinHandle.selectEntered.AddListener(_ => PullPin());
            if (nozzleHandle)
            {
                nozzleHandle.selectEntered.AddListener(a => nozzleHand = a.interactorObject);
                nozzleHandle.selectExited.AddListener(_ => { nozzleHand = null; ResetNozzle(); });
                // 핀·노즐을 잡은 손으로도 트리거를 당기면 분사되게 (두 손 조작 편의)
                nozzleHandle.activated.AddListener(_ => triggerHeld = true);
                nozzleHandle.deactivated.AddListener(_ => triggerHeld = false);
            }
            BuildSpray();
        }

        void OnGrabbed(SelectEnterEventArgs a)
        {
            Held = this;
            if (!taken)
            {
                taken = true;
                ScenarioEvents.Raise("extinguisher_taken");
                if (!PinPulled) Say("안전핀(노란 고리)을 다른 손으로 잡아 뽑으세요.", 5);
            }
        }

        void BuildSpray()
        {
            sprayOrigin = new GameObject("SprayOrigin").transform;
            sprayOrigin.SetParent(transform, false);
            var go = new GameObject("Powder");
            go.transform.SetParent(sprayOrigin, false);
            spray = go.AddComponent<ParticleSystem>();
            spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = spray.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.55f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(.08f, .18f);
            main.startColor = new Color(.97f, .96f, .92f, .55f);
            main.gravityModifier = .12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            var em = spray.emission;
            em.rateOverTime = 260;
            var sh = spray.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = coneAngle * .55f;
            sh.radius = .01f;
            var size = spray.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .4f, 1, 5.5f));
            var vel = spray.limitVelocityOverLifetime;
            vel.enabled = true;
            vel.limit = 1.2f;
            vel.dampen = .12f;
            var col = spray.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.9f, .9f, .88f), 1) },
                      new[] { new GradientAlphaKey(.7f, 0), new GradientAlphaKey(.35f, .5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var c = spray.collision;
            c.enabled = true;
            c.type = ParticleSystemCollisionType.World;
            c.quality = ParticleSystemCollisionQuality.Low;
            c.dampen = .6f;
            c.bounce = .05f;
            c.lifetimeLoss = .15f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = powderMaterial;
            r.sortingFudge = -2;

            hiss = gameObject.AddComponent<AudioSource>();
            hiss.playOnAwake = false;
            hiss.loop = true;
            hiss.spatialBlend = 1;
            hiss.minDistance = .5f;
            hiss.maxDistance = 12;
            hiss.volume = .55f;
            hiss.clip = Noise();
        }

        static AudioClip noise;
        static AudioClip Noise()
        {
            if (noise) return noise;
            const int rate = 44100;
            var d = new float[rate];
            var rnd = new System.Random(7);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float w = (float)(rnd.NextDouble() * 2 - 1);
                lp = Mathf.Lerp(lp, w, .35f);
                d[i] = lp * .6f;
            }
            noise = AudioClip.Create("ExtinguisherHiss", d.Length, 1, rate, false);
            noise.SetData(d, 0);
            return noise;
        }

        public void PullPin()
        {
            if (PinPulled) return;
            PinPulled = true;
            if (pinHandle) pinHandle.enabled = false;
            if (safetyPin)
            {
                safetyPin.SetParent(null, true);
                var rb = safetyPin.gameObject.AddComponent<Rigidbody>();
                rb.mass = .02f;
                rb.linearVelocity = (body ? body.linearVelocity : Vector3.zero) + transform.rotation * new Vector3(0, .3f, -.8f);
                rb.angularVelocity = Random.insideUnitSphere * 8;
                foreach (var c in safetyPin.GetComponentsInChildren<Collider>()) c.isTrigger = false;
                Destroy(safetyPin.gameObject, 20);
            }
            ScenarioEvents.Raise("extinguisher_pin");
            Say("핀 제거. 노즐을 불 쪽(아래)으로 향하고 레버(트리거)를 꽉 쥐세요.", 5);
        }

        void Update()
        {
            DesktopInput();

            // 꺼내기 전에는 보관대에 고정, 놓은 뒤에는 떨어짐
            if (body)
            {
                bool held = grab.isSelected || desktopHeld;
                if (!taken || held) body.isKinematic = true;
                else if (body.isKinematic) body.isKinematic = false;
            }

            bool want = (triggerHeld || forceTrigger) && (grab.isSelected || desktopHeld);
            if (want && !PinPulled && !warned) { warned = true; Say("안전핀을 먼저 뽑아야 레버가 눌립니다.", 3); }
            if (!want) warned = false;
            bool on = want && PinPulled && remaining > 0;
            if (lever) lever.localRotation = leverRest * Quaternion.AngleAxis(want && PinPulled ? leverPressAngle : 0, leverAxis);

            Aim();
            SetSpraying(on);
            if (!on) return;

            remaining -= Time.deltaTime;
            if (remaining <= 0) { Say("소화기가 비었습니다. 진화되지 않았다면 즉시 대피하세요.", 5); return; }
            if (!ScenarioEvents.HasRaised("extinguisher_spray")) ScenarioEvents.Raise("extinguisher_spray");

            // 분사 원뿔 안의 불에 소화량 적용 (불의 아래쪽(밑동)을 겨냥할수록 효과가 큼)
            var o = sprayOrigin.position;
            var f = sprayOrigin.forward;
            foreach (var fire in FireHazard.All)
            {
                if (!fire || fire.IsOut) continue;
                var basePos = fire.transform.position + Vector3.up * .15f;
                var to = basePos - o;
                float dist = to.magnitude;
                if (dist > range + fire.BurnRadius) continue;
                float ang = Vector3.Angle(f, to);
                float allowed = coneAngle + Mathf.Rad2Deg * Mathf.Atan2(fire.BurnRadius * .8f, Mathf.Max(.3f, dist));
                if (ang > allowed) continue;
                if (!fire.extinguishable)
                {
                    if (!bigFireWarned) { bigFireWarned = true; Say("불이 너무 커서 소화기로 끌 수 없습니다. 즉시 대피하세요!", 5); }
                    continue;
                }
                float aimBonus = Mathf.Lerp(1.3f, .6f, ang / allowed);
                float near = Mathf.Lerp(1, .5f, Mathf.Clamp01((dist - 1.5f) / range));
                fire.ApplyExtinguisher(Time.deltaTime * power * aimBonus * near);
            }
        }

        void Aim()
        {
            if (!nozzle) { sprayOrigin.SetPositionAndRotation(transform.position + transform.up * .2f, transform.rotation); return; }
            if (nozzleHand != null)
            {
                // 다른 손이 노즐을 잡고 있으면 노즐이 그 손을 따라가고 그 손 방향으로 분사
                var hand = nozzleHand.GetAttachTransform(nozzleHandle);
                nozzle.SetPositionAndRotation(hand.position, Quaternion.LookRotation(hand.forward, hand.up) * Quaternion.Euler(90, 0, 0));
                sprayOrigin.SetPositionAndRotation(hand.position + hand.forward * .06f, Quaternion.LookRotation(hand.forward));
                return;
            }
            Transform aim = null;
            if (desktopHeld && Camera.main) aim = Camera.main.transform;
            else if (grab.isSelected) aim = grab.interactorsSelecting[0].transform;
            var dir = aim ? Quaternion.AngleAxis(12, aim.right) * aim.forward : -transform.up;
            // 노즐 끝 (호스 끝의 메시 바닥)
            var tip = nozzle.position;
            var rs = nozzle.GetComponentInChildren<Renderer>();
            if (rs) tip = rs.bounds.center + Vector3.down * rs.bounds.extents.y;
            if (aimOverride) dir = (aimOverride.position - tip).normalized;
            sprayOrigin.SetPositionAndRotation(tip, Quaternion.LookRotation(dir));
        }

        void ResetNozzle()
        {
            if (!nozzle) return;
            nozzle.SetParent(nozzleParent, false);
            nozzle.localPosition = nozzleRestPos;
            nozzle.localRotation = nozzleRestRot;
        }

        void SetSpraying(bool on)
        {
            if (on == Spraying) return;
            Spraying = on;
            if (on) { spray.Play(true); hiss.Play(); }
            else { spray.Stop(true, ParticleSystemStopBehavior.StopEmitting); hiss.Stop(); }
        }

        void Say(string line, float seconds)
        {
            var hud = ScenarioManager.Instance ? ScenarioManager.Instance.Hud : null;
            if (hud) hud.ShowSubtitle("소화기", line, seconds);
        }

        // ---------- PC 테스트용 ----------
        void DesktopInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (!DesktopFallbackController.Active) return;
            var k = Keyboard.current;
            var m = Mouse.current;
            var cam = Camera.main;
            if (k == null || !cam) return;
            if (k.gKey.wasPressedThisFrame)
            {
                if (desktopHeld) Drop();
                else if (Held == null && Vector3.Distance(cam.transform.position, transform.position) < 1.8f && DesktopNearest(cam.transform.position) == this)
                {
                    desktopHeld = true;
                    Held = this;
                    OnGrabbed(null);
                    transform.SetParent(cam.transform, true);
                    transform.localPosition = new Vector3(.25f, -.55f, .45f);
                    transform.localRotation = Quaternion.identity;
                }
            }
            if (desktopHeld)
            {
                if (k.pKey.wasPressedThisFrame) PullPin();
                triggerHeld = m != null && m.leftButton.isPressed;
            }
#endif
        }

        void Drop()
        {
            desktopHeld = false;
            triggerHeld = false;
            if (Held == this) Held = null;
            transform.SetParent(null, true);
        }

        static ExtinguisherTool DesktopNearest(Vector3 p)
        {
            ExtinguisherTool best = null;
            float bd = float.MaxValue;
            foreach (var e in FindObjectsByType<ExtinguisherTool>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(p, e.transform.position);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        void OnDisable() { if (Held == this) Held = null; }
        void OnDestroy() { if (Held == this) Held = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Held = null; }
    }
}
