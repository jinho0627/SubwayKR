using UnityEngine;

namespace SubwayEdu
{
    /// <summary>
    /// 짧은 효과음을 코드로 만든다 (음성·음원 파일이 없어도 진행이 막히지 않게).
    /// 클릭, 공기 빠지는 소리, 인터폰 호출음, 경보, 분말 분사, 진압 완료음.
    /// </summary>
    public static class EduSound
    {
        const int Rate = 22050;
        static AudioClip click, hiss, ring, alarm, spray, done, crackle;

        public static AudioClip Click => click ? click : click = Make("click", .05f, t => Mathf.Sin(t * 2 * Mathf.PI * 1800) * Mathf.Exp(-t * 90));
        public static AudioClip Hiss => hiss ? hiss : hiss = Make("air_hiss", 2.5f, t => Noise() * .5f * Mathf.Clamp01(t * 8) * Mathf.Clamp01((2.5f - t) * 2));
        public static AudioClip Ring => ring ? ring : ring = Make("intercom_ring", 1.2f, t => (t % .4f < .25f ? 1 : 0) * Mathf.Sin(t * 2 * Mathf.PI * 880) * .4f);
        public static AudioClip Alarm => alarm ? alarm : alarm = Make("alarm", 2f, t => Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * (t % 1f < .5f ? 950 : 750))) * .18f);
        public static AudioClip Spray => spray ? spray : spray = Make("powder", 1f, t => Noise() * .45f);
        public static AudioClip Done => done ? done : done = Make("done", .6f, t => (Mathf.Sin(t * 2 * Mathf.PI * (t < .2f ? 660 : 990))) * .35f * Mathf.Exp(-t * 3));
        public static AudioClip Crackle => crackle ? crackle : crackle = Make("crackle", 2f, t => (Random.value < .02f ? Random.Range(-.8f, .8f) : Noise() * .06f));

        static float Noise() => Random.Range(-1f, 1f);

        static AudioClip Make(string name, float seconds, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1, 1);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>장치 위치에서 한 번 재생 (3D).</summary>
        public static void PlayAt(AudioClip clip, Vector3 pos, float volume = 1)
        {
            var go = new GameObject("sfx_" + clip.name);
            go.transform.position = pos;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip; a.volume = volume; a.spatialBlend = 1; a.minDistance = 1; a.maxDistance = 20;
            a.Play();
            Object.Destroy(go, clip.length + .1f);
        }
    }
}
