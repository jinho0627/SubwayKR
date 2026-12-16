using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>
    /// 불. 크기는 intensity(0~1)에 비례. 소화기 쪽에서 ApplyExtinguisher 를 호출하면 꺼진다.
    /// 머리가 가까우면 열 노출 경고를 띄우고 노출도를 올린다.
    /// </summary>
    public class FireHazard : MonoBehaviour
    {
        public string fireId = "fire";
        [Range(0, 1)] public float intensity = .6f;
        [Tooltip("초당 커지는 양 (0 이면 그대로)")] public float growthPerSecond = .004f;
        [Tooltip("소화 가능한 불인지 (큰 불은 false)")] public bool extinguishable = true;
        [Tooltip("소화에 필요한 총 분사량(초). 소화기 1회 분사 ≈ 1")] public float toughness = 4;
        [Tooltip("열 위험 반경 (intensity 1 기준, m)")] public float heatRadius = 2.2f;
        [Tooltip("이 반경 안에 들어가면 즉시 위험 (intensity 1 기준)")] public float burnRadius = .8f;
        [Tooltip("불이 이 크기 이상 커지면 소화기로 끌 수 없게 됨 (0 이면 사용 안 함)")] [Range(0, 1)] public float uncontrollableAt = 0;
        public Light fireLight;
        public float lightIntensity = 6;
        public ParticleSystem[] systems;

        public static readonly List<FireHazard> All = new List<FireHazard>();
        public bool IsOut { get; private set; }
        Vector3[] baseScales;
        float[] baseRates;
        float seed;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            if (systems == null || systems.Length == 0) systems = GetComponentsInChildren<ParticleSystem>(true);
            if (!fireLight) fireLight = GetComponentInChildren<Light>(true);
            baseScales = new Vector3[systems.Length];
            baseRates = new float[systems.Length];
            for (int i = 0; i < systems.Length; i++)
            {
                baseScales[i] = systems[i].transform.localScale;
                baseRates[i] = systems[i].emission.rateOverTimeMultiplier;
            }
            seed = Random.value * 100;
            Apply();
        }

        void Update()
        {
            if (IsOut) return;
            if (growthPerSecond > 0 && ScenarioManager.Running) intensity = Mathf.Clamp01(intensity + growthPerSecond * Time.deltaTime);
            if (uncontrollableAt > 0 && extinguishable && intensity >= uncontrollableAt)
            {
                extinguishable = false;
                ScenarioEvents.Raise("fire_uncontrollable");
            }
            Apply();
        }

        void Apply()
        {
            float k = IsOut ? 0 : Mathf.Lerp(.25f, 1, intensity);
            for (int i = 0; i < systems.Length; i++)
            {
                var em = systems[i].emission;
                em.rateOverTimeMultiplier = baseRates[i] * (IsOut ? 0 : Mathf.Lerp(.35f, 1, intensity));
                systems[i].transform.localScale = baseScales[i] * Mathf.Max(.01f, k);
            }
            if (fireLight)
            {
                float t = Time.time * 9 + seed;
                float flick = .78f + .22f * Mathf.PerlinNoise(t, seed) + .08f * Mathf.Sin(t * 2.3f);
                fireLight.intensity = IsOut ? 0 : lightIntensity * k * flick;
            }
        }

        public float HeatRadius => IsOut ? 0 : heatRadius * Mathf.Lerp(.35f, 1, intensity);
        public float BurnRadius => IsOut ? 0 : burnRadius * Mathf.Lerp(.35f, 1, intensity);

        /// <summary>소화기 분사 1프레임 분량 = Time.deltaTime 정도를 넣으면 된다.</summary>
        public void ApplyExtinguisher(float amount)
        {
            if (IsOut || !extinguishable) return;
            intensity -= amount / Mathf.Max(.01f, toughness);
            if (intensity <= 0) Extinguish();
        }

        public void Extinguish()
        {
            if (IsOut) return;
            intensity = 0;
            IsOut = true;
            Apply();
            foreach (var s in systems) s.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            ScenarioEvents.Raise(ScenarioEvents.FireExtinguished);
            ScenarioEvents.Raise(ScenarioEvents.FireExtinguished + ":" + fireId);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1, .4f, 0, .5f);
            Gizmos.DrawWireSphere(transform.position, heatRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, burnRadius);
        }
    }
}
