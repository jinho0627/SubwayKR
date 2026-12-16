using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SubwayVR.Scenarios.EditorTools
{
    /// <summary>연기·불 프리팹 생성.</summary>
    static class ScenarioVfxBuilder
    {
        static Material smokeMat, fireMat, emberMat, hazeMat;

        public static void Materials()
        {
            var puff = ScenarioAssets.ParticleTexture("SmokePuff", true);
            var soft = ScenarioAssets.ParticleTexture("SoftGlow", false);
            smokeMat = ScenarioAssets.Particle("P_Smoke", puff, new Color(1, 1, 1, 1), false);
            hazeMat = ScenarioAssets.Particle("P_Haze", puff, new Color(1, 1, 1, .7f), false);
            fireMat = ScenarioAssets.Particle("P_Fire", puff, Color.white, true);
            emberMat = ScenarioAssets.Particle("P_Ember", soft, Color.white, true);
        }

        static ParticleSystem NewSystem(Transform parent, string name, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 3;
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            main.loop = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            return ps;
        }

        static Gradient Grad(params (float t, Color c)[] keys)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[keys.Length];
            var ak = new GradientAlphaKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                ck[i] = new GradientColorKey(keys[i].c, keys[i].t);
                ak[i] = new GradientAlphaKey(keys[i].c.a, keys[i].t);
            }
            g.SetKeys(ck, ak);
            return g;
        }

        static void SizeCurve(ParticleSystem ps, float a, float mid, float b)
        {
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, a), new Keyframe(.35f, mid), new Keyframe(1, b)));
        }

        static void Noise(ParticleSystem ps, float strength, float freq)
        {
            var n = ps.noise;
            n.enabled = true;
            n.strength = strength;
            n.frequency = freq;
            n.scrollSpeed = .4f;
            n.quality = ParticleSystemNoiseQuality.Low;
        }

        /// <summary>불 프리팹. s = 크기 배율 (작은 불 1, 큰 불 ~3).</summary>
        public static GameObject Fire(string name, float s, bool large)
        {
            var root = new GameObject(name);
            var fire = root.AddComponent<FireHazard>();

            // 불꽃
            var flames = NewSystem(root.transform, "Flames", fireMat, Vector3.zero);
            var m = flames.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(.45f, large ? 1.1f : .85f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.5f * s, 1.3f * s);
            m.startSize = new ParticleSystem.MinMaxCurve(.25f * s, .55f * s);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.gravityModifier = -.06f;
            m.maxParticles = large ? 500 : 160;
            m.startColor = Color.white;
            var em = flames.emission; em.rateOverTime = large ? 220 : 55;
            var sh = flames.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6; sh.radius = .16f * s; sh.rotation = new Vector3(-90, 0, 0);
            var col = flames.colorOverLifetime; col.enabled = true;
            col.color = Grad((0, new Color(1, .85f, .45f, 0)), (.12f, new Color(1, .7f, .25f, 1)), (.5f, new Color(1, .32f, .06f, .75f)), (1, new Color(.35f, .1f, .04f, 0)));
            SizeCurve(flames, .7f, 1, .25f);
            Noise(flames, .35f * s, 1.4f);
            var rot = flames.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);

            // 불씨
            var embers = NewSystem(root.transform, "Embers", emberMat, new Vector3(0, .1f * s, 0));
            m = embers.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1, 2.2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.8f * s, 2.2f * s);
            m.startSize = new ParticleSystem.MinMaxCurve(.015f, .045f);
            m.startColor = new Color(1, .6f, .2f);
            m.gravityModifier = -.02f;
            m.maxParticles = large ? 200 : 60;
            em = embers.emission; em.rateOverTime = large ? 45 : 12;
            sh = embers.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 20; sh.radius = .2f * s; sh.rotation = new Vector3(-90, 0, 0);
            col = embers.colorOverLifetime; col.enabled = true;
            col.color = Grad((0, new Color(1, .8f, .4f, 1)), (.7f, new Color(1, .35f, .1f, .8f)), (1, new Color(.5f, .1f, 0, 0)));
            Noise(embers, .9f, 2);

            // 불에서 올라가는 연기
            var smoke = NewSystem(root.transform, "Smoke", smokeMat, new Vector3(0, .55f * s, 0));
            m = smoke.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(large ? 6 : 4, large ? 9 : 6);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.5f * s, 1f * s);
            m.startSize = new ParticleSystem.MinMaxCurve(.5f * s, 1f * s);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = new Color(.1f, .095f, .09f);
            m.gravityModifier = -.01f;
            m.maxParticles = large ? 400 : 120;
            em = smoke.emission; em.rateOverTime = large ? 40 : 9;
            sh = smoke.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14; sh.radius = .22f * s; sh.rotation = new Vector3(-90, 0, 0);
            col = smoke.colorOverLifetime; col.enabled = true;
            col.color = Grad((0, new Color(.1f, .09f, .08f, 0)), (.15f, new Color(.12f, .11f, .1f, .75f)), (.7f, new Color(.18f, .17f, .16f, .45f)), (1, new Color(.22f, .21f, .2f, 0)));
            SizeCurve(smoke, .6f, 1.4f, 2.6f);
            Noise(smoke, .3f * s, .6f);
            var rot2 = smoke.rotationOverLifetime; rot2.enabled = true; rot2.z = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            var lim = smoke.limitVelocityOverLifetime; lim.enabled = true; lim.limit = .6f * s; lim.dampen = .08f;

            // 빛
            var light = new GameObject("FireLight").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0, .45f * s, 0);
            light.type = LightType.Point;
            light.color = new Color(1, .55f, .22f);
            light.range = large ? 10 : 4.5f;
            light.shadows = LightShadows.None;
            root.AddComponent<EmergencyLightMarker>(); // 정전 연출에서 끄지 않음

            fire.fireLight = light;
            fire.lightIntensity = large ? 14 : 5;
            fire.heatRadius = large ? 3.6f : 1.7f;
            fire.burnRadius = large ? 1.3f : .45f;
            fire.extinguishable = !large;
            fire.toughness = large ? 999 : 3.5f;
            fire.growthPerSecond = large ? .002f : .006f;
            fire.intensity = large ? .85f : .45f;
            fire.systems = new[] { flames, embers, smoke };
            return root;
        }

        /// <summary>상자 영역 연기 (천장에 고이는 연기층). size 는 영역 크기.</summary>
        public static GameObject SmokeLayer(string name, Vector3 size, float density = 1, bool haze = false)
        {
            var root = new GameObject(name);
            var vol = root.AddComponent<SmokeVolume>();
            vol.size = size;
            vol.edgeFade = Mathf.Min(1.5f, Mathf.Min(size.x, size.z) * .3f);

            // 천장 쪽 짙은 층
            var top = NewSystem(root.transform, "CeilingSmoke", haze ? hazeMat : smokeMat, new Vector3(0, size.y * .28f, 0));
            var m = top.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(9, 14);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.02f, .12f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = haze ? new Color(.3f, .29f, .28f) : new Color(.16f, .15f, .14f);
            float area = size.x * size.z;
            m.maxParticles = Mathf.Clamp((int)(area * 3 * density), 60, 450);
            var em = top.emission; em.rateOverTime = Mathf.Clamp(area * .28f * density, 6, 45);
            var sh = top.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size.x * .9f, size.y * .3f, size.z * .95f);
            var col = top.colorOverLifetime; col.enabled = true;
            float a = haze ? .35f : .62f;
            col.color = Grad((0, new Color(1, 1, 1, 0)), (.25f, new Color(1, 1, 1, a)), (.75f, new Color(1, 1, 1, a * .8f)), (1, new Color(1, 1, 1, 0)));
            SizeCurve(top, .7f, 1, 1.3f);
            Noise(top, .12f, .35f);
            var rot = top.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-.15f, .15f);

            // 아래로 내려오는 옅은 연기 (서 있으면 머리 높이)
            var low = NewSystem(root.transform, "LowerHaze", hazeMat, new Vector3(0, -size.y * .1f, 0));
            m = low.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(8, 12);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.01f, .08f);
            m.startSize = new ParticleSystem.MinMaxCurve(1, 2);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = new Color(.25f, .24f, .23f);
            m.maxParticles = Mathf.Clamp((int)(area * 1.5f * density), 30, 220);
            em = low.emission; em.rateOverTime = Mathf.Clamp(area * .12f * density, 3, 20);
            sh = low.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size.x * .85f, size.y * .35f, size.z * .9f);
            col = low.colorOverLifetime; col.enabled = true;
            col.color = Grad((0, new Color(1, 1, 1, 0)), (.3f, new Color(1, 1, 1, haze ? .18f : .3f)), (1, new Color(1, 1, 1, 0)));
            Noise(low, .1f, .3f);

            vol.particles = new[] { top, low };
            return root;
        }

        /// <summary>불 없이 연기만 뿜는 발생원 (연기 시나리오: 차량 하부 발화 등).</summary>
        public static GameObject SmokeSource(string name)
        {
            var root = new GameObject(name);
            var ps = NewSystem(root.transform, "SmokeColumn", smokeMat, Vector3.zero);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(5, 8);
            m.startSpeed = new ParticleSystem.MinMaxCurve(.4f, .9f);
            m.startSize = new ParticleSystem.MinMaxCurve(.5f, 1);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = new Color(.12f, .115f, .11f);
            m.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = 14;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25; sh.radius = .35f; sh.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad((0, new Color(1, 1, 1, 0)), (.15f, new Color(1, 1, 1, .7f)), (1, new Color(1, 1, 1, 0)));
            SizeCurve(ps, .6f, 1.5f, 3);
            Noise(ps, .3f, .5f);
            return root;
        }

        public static GameObject SavePrefab(GameObject go, string file)
        {
            string path = ScenarioAssets.Out + "Prefabs/" + file + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
