using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>조명 깜빡임 (정전 직전 연출 / 고장난 조명).</summary>
    public class FlickerLight : MonoBehaviour
    {
        public float baseIntensity = 1;
        public float speed = 14;
        [Range(0, 1)] public float depth = .7f;
        Light l;
        float seed;
        void Awake() { l = GetComponent<Light>(); seed = Random.value * 50; if (l && baseIntensity <= 0) baseIntensity = l.intensity; }
        void Update()
        {
            if (!l) return;
            float n = Mathf.PerlinNoise(Time.time * speed, seed);
            l.intensity = baseIntensity * (n < .25f ? 1 - depth : 1);
        }
    }
}
