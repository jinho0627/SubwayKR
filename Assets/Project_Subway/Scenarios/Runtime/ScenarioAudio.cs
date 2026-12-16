using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>외부 음원 없이 코드로 만든 경보음·안내 차임·정전음. 실제 음원이 생기면 클립만 바꿔 끼우면 된다.</summary>
    public class ScenarioAudio : MonoBehaviour
    {
        public AudioClip alarmClip, chimeClip, dingClip, powerDownClip;
        [Range(0, 1)] public float alarmVolume = .22f;
        AudioSource loop, shot;
        const int Rate = 44100;

        public static ScenarioAudio Create(Transform parent)
        {
            var existing = parent.GetComponentInChildren<ScenarioAudio>();
            if (existing) return existing;
            var go = new GameObject("Scenario Audio");
            go.transform.SetParent(parent, false);
            return go.AddComponent<ScenarioAudio>();
        }

        void Awake()
        {
            loop = gameObject.AddComponent<AudioSource>();
            loop.loop = true;
            loop.spatialBlend = 0;
            loop.playOnAwake = false;
            shot = gameObject.AddComponent<AudioSource>();
            shot.spatialBlend = 0;
            shot.playOnAwake = false;
            if (!alarmClip) alarmClip = Make("Alarm", 2f, t =>
            {
                // 비상벨: 900Hz/700Hz 교대 + 약한 배음
                float f = (t % 1f) < .5f ? 880 : 690;
                float s = Mathf.Sin(2 * Mathf.PI * f * t) + .3f * Mathf.Sin(4 * Mathf.PI * f * t);
                return s * .45f;
            });
            if (!chimeClip) chimeClip = Make("Chime", 1.6f, t =>
            {
                float f = t < .4f ? 659 : t < .8f ? 523 : t < 1.2f ? 587 : 392;
                float env = Mathf.Exp(-((t % .4f) * 6));
                return Mathf.Sin(2 * Mathf.PI * f * t) * env * .5f;
            });
            if (!dingClip) dingClip = Make("Ding", .5f, t => Mathf.Sin(2 * Mathf.PI * 1320 * t) * Mathf.Exp(-t * 9) * .4f);
            if (!powerDownClip) powerDownClip = Make("PowerDown", 1.4f, t =>
            {
                float f = Mathf.Lerp(180, 35, t / 1.4f);
                return (Mathf.Sin(2 * Mathf.PI * f * t) + .5f * Random.Range(-1f, 1f) * Mathf.Exp(-t * 4)) * .5f * (1 - t / 1.4f);
            });
        }

        static AudioClip Make(string n, float seconds, System.Func<float, float> fn)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            for (int i = 0; i < count; i++) data[i] = fn(i / (float)Rate);
            var c = AudioClip.Create(n, count, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        public void StartAlarm()
        {
            loop.clip = alarmClip;
            loop.volume = alarmVolume;
            loop.Play();
        }

        public void StopAlarm() => loop.Stop();
        public void Chime() => shot.PlayOneShot(chimeClip, .6f);
        public void Ding() => shot.PlayOneShot(dingClip, .5f);
        public void PowerDown() => shot.PlayOneShot(powerDownClip, .8f);
    }
}
