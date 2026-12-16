using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>상자 영역 + 가장자리 페이드. 영역 안에 머리가 있으면 연기 농도가 올라간다.</summary>
    public class SmokeVolume : MonoBehaviour
    {
        public Vector3 size = new Vector3(4, 3, 10);
        [Tooltip("가장자리에서 농도가 0 → 1 로 올라가는 거리")] public float edgeFade = 1.5f;
        [Range(0, 1)] public float strength = 1;
        [Tooltip("시나리오 시작 후 이 시간(초)이 지나야 연기가 차기 시작")] public float startDelay;
        public ParticleSystem[] particles;

        public static readonly List<SmokeVolume> All = new List<SmokeVolume>();
        float[] baseRates;
        public float BuildUp { get; private set; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            if (particles == null || particles.Length == 0) particles = GetComponentsInChildren<ParticleSystem>(true);
            baseRates = new float[particles.Length];
            for (int i = 0; i < particles.Length; i++)
            {
                baseRates[i] = particles[i].emission.rateOverTimeMultiplier;
                var em = particles[i].emission;
                em.rateOverTimeMultiplier = 0;
            }
        }

        /// <summary>buildUp 0~1 : 시나리오 매니저가 시간에 따라 올려줌.</summary>
        public void SetBuildUp(float elapsed, float buildTime)
        {
            BuildUp = Mathf.Clamp01((elapsed - startDelay) / Mathf.Max(.01f, buildTime));
            for (int i = 0; i < particles.Length; i++)
            {
                var em = particles[i].emission;
                em.rateOverTimeMultiplier = baseRates[i] * Mathf.Lerp(.15f, 1, BuildUp) * (BuildUp > 0 ? 1 : 0);
            }
        }

        public float Weight(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            var h = size * .5f;
            float dx = h.x - Mathf.Abs(local.x), dy = h.y - Mathf.Abs(local.y), dz = h.z - Mathf.Abs(local.z);
            float d = Mathf.Min(dx, Mathf.Min(dy, dz));
            if (d <= 0) return 0;
            return Mathf.Clamp01(d / Mathf.Max(.01f, edgeFade)) * strength * BuildUp;
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(.4f, .4f, .4f, .15f);
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.color = new Color(.2f, .2f, .2f, .8f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
