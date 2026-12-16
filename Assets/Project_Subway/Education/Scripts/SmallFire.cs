using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace SubwayEdu
{
    /// <summary>
    /// 소화기로 끌 수 있는 작은 초기 화재 (확산·랜덤·시간제한 없음).
    /// 불의 하단 목표(Trigger Collider)에 분말이 닿는 동안 진압값이 쌓이고, 진행에 따라 화염·연기·빛이 줄어 완전히 꺼진다.
    /// 잘못 조준해도 불이 커지거나 진압값이 초기화되지 않는다.
    /// requiredSprayTime 은 게임 판정값이며 실제 소화 성능이 아니다.
    /// </summary>
    public class SmallFire : MonoBehaviour, ISprayTarget
    {
        public ParticleSystem[] flames;
        public ParticleSystem smoke;
        public Light fireLight;
        public Collider target;
        public AudioSource crackle;
        [Tooltip("목표에 이만큼(초) 분사하면 꺼짐. Inspector에서 조절")]
        public float requiredSprayTime = 4f;

        public UnityEvent onExtinguished = new UnityEvent();

        public float Progress { get; private set; }
        public bool Done { get; private set; }

        float baseIntensity;
        float[] baseRates, baseSizes;
        float smokeRate;
        Vector3 baseScale;

        void Awake()
        {
            baseIntensity = fireLight ? fireLight.intensity : 0;
            baseRates = new float[flames.Length]; baseSizes = new float[flames.Length];
            for (int i = 0; i < flames.Length; i++) { baseRates[i] = flames[i].emission.rateOverTimeMultiplier; baseSizes[i] = flames[i].main.startSizeMultiplier; }
            if (smoke) smokeRate = smoke.emission.rateOverTimeMultiplier;
            baseScale = transform.localScale;
            if (crackle) { crackle.clip = EduSound.Crackle; crackle.loop = true; crackle.Play(); }
        }

        void Update()
        {
            if (Done || !fireLight) return;
            fireLight.intensity = baseIntensity * (1 - Progress * .85f) * (0.85f + Mathf.PerlinNoise(Time.time * 6, 0) * .3f);
        }

        public void ApplySpray(float seconds)
        {
            if (Done) return;
            Progress = Mathf.Clamp01(Progress + seconds / Mathf.Max(.1f, requiredSprayTime));
            float k = 1 - Progress;
            for (int i = 0; i < flames.Length; i++)
            {
                var e = flames[i].emission; e.rateOverTimeMultiplier = baseRates[i] * Mathf.Max(.05f, k);
                var m = flames[i].main; m.startSizeMultiplier = baseSizes[i] * Mathf.Lerp(.35f, 1f, k);
            }
            if (Progress >= 1f) Extinguish();
        }

        public void Extinguish()
        {
            if (Done) return;
            Done = true;
            foreach (var f in flames) f.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (smoke) { var e = smoke.emission; e.rateOverTimeMultiplier = smokeRate * .3f; }
            if (fireLight) fireLight.enabled = false;
            if (target) target.enabled = false;
            if (crackle) crackle.Stop();
            EduSound.PlayAt(EduSound.Done, transform.position);
            onExtinguished.Invoke();
            StartCoroutine(FadeSmoke());
        }

        IEnumerator FadeSmoke()
        {
            yield return new WaitForSeconds(2.5f);
            if (smoke) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            yield return new WaitForSeconds(8f);
            // 숨은 파티클과 화염 조명이 남지 않게 전체를 끈다
            gameObject.SetActive(false);
        }
    }
}
