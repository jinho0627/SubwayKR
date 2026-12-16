using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;

namespace SubwayVR.Scenarios.EditorTools
{
    /// <summary>시나리오 씬을 잠시 함께 열어 미리보기 이미지를 찍고 다시 닫는다 (Scenario_Preview 폴더).</summary>
    public static class ScenarioPreview
    {
        const string Out = "Scenario_Preview/";

        [MenuItem("Tools/SubwayVR/Scenarios/Capture previews")]
        public static string CaptureAll()
        {
            var sb = new StringBuilder();
            Directory.CreateDirectory(Out);
            Shoot(sb, "Scenario_01_Smoke", new[]
            {
                ("S1_Train", new V(13.26f, 1.5f, 4.6f), new V(13.3f, 1.3f, 13), 70f),
                ("S1_Platform", new V(16.2f, 1.55f, -3f), new V(19f, 1.3f, 6f), 70f),
            }, 18);
            Shoot(sb, "Scenario_02_SmallFire", new[]
            {
                ("S2_Fire", new V(13.2f, 1.4f, 7.5f), new V(12.5f, .5f, 12.2f), 65f),
                ("S2_CarEnd_Front", new V(13.27f, 1.5f, 12.5f), new V(13.27f, 1.0f, 15.85f), 70f),
                ("S2_CarEnd_Rear", new V(13.27f, 1.4f, -7.8f), new V(13.0f, .9f, -10.8f), 70f),
            }, 10);
            Shoot(sb, "Scenario_03_LargeFire_Tunnel", new[]
            {
                ("S3_PlatformDetour", new V(16f, 1.55f, -1f), new V(20f, 1.2f, 6f), 72f),
                ("S3_StairFire", new V(17f, 1.4f, 2.5f), new V(22f, 1.2f, 2.5f), 70f),
                ("S3_Gate", new V(17.5f, 1.55f, 9f), new V(15.8f, 1.2f, 14.6f), 66f),
                ("S3_Stairs", new V(15.8f, 1.5f, 14.0f), new V(15.8f, -.6f, 19f), 72f),
                ("S3_Walkway", new V(15.8f, .55f, 24f), new V(15.9f, .1f, 40f), 70f),
                ("S3_Door", new V(15.7f, .5f, 33f), new V(16.4f, .0f, 40f), 70f),
                ("S3_SafeRoom", new V(23f, .6f, 40f), new V(28.4f, .5f, 40f), 75f),
            }, 25);
            return sb.ToString();
        }

        /// <summary>개발용: 시나리오 씬 하나에서 한 장 찍기.</summary>
        public static string ShootOne(string scenario, string name, V pos, V look, float fov = 70)
        {
            var sb = new StringBuilder();
            Directory.CreateDirectory(Out);
            Shoot(sb, scenario, new[] { (name, pos, look, fov) }, 5);
            return sb.ToString();
        }

        static void Shoot(StringBuilder sb, string scenario, (string name, V pos, V look, float fov)[] shots, float simulate)
        {
            string path = ScenarioAssets.Root + "Scenes/" + scenario + ".unity";
            if (!File.Exists(path)) { sb.AppendLine("없음 " + path); return; }
            var prevActive = SceneManager.GetActiveScene();
            bool envOpened = false;
            Scene env = default;
            bool envPresent = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s => s.isLoaded && s.GetRootGameObjects().Any(g => g.name.StartsWith("01  Train")));
            if (!envPresent)
            {
                env = EditorSceneManager.OpenScene(ScenarioBuilder.EnvScene, OpenSceneMode.Additive);
                envOpened = true;
            }
            var scn = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scn);
            Camera cam = null;
            try
            {
                var mgr = Object.FindObjectsByType<ScenarioManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(m => m.gameObject.scene == scn);
                var d = mgr ? mgr.definition : null;
                if (d)
                {
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.Exponential;
                    RenderSettings.fogDensity = Mathf.Lerp(d.baseFogDensity, d.crouchedFogDensity, .6f);
                    RenderSettings.fogColor = d.fogColor;
                }
                // 숨김 규칙 미리 적용 (닫을 때 되돌림). 사용자가 열어 둔 환경 씬을 더럽히지 않도록 렌더러만 잠시 끈다
                var hidden = new System.Collections.Generic.List<Renderer>();
                if (d && d.hideInEnvironment != null)
                    foreach (var rule in d.hideInEnvironment)
                    {
                        var p = rule.Split('|');
                        float minZ = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), maxZ = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
                        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                        {
                            if (t.gameObject.scene == scn || t.name != p[0] || !t.gameObject.activeSelf) continue;
                            var r = t.GetComponent<Renderer>();
                            float z = r ? r.bounds.center.z : t.position.z;
                            if (z >= minZ && z <= maxZ)
                                foreach (var hr in t.GetComponentsInChildren<Renderer>())
                                    if (!hr.forceRenderingOff) { hr.forceRenderingOff = true; hidden.Add(hr); }
                        }
                    }
                foreach (var ps in scn.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ParticleSystem>(true)))
                    ps.Simulate(simulate, false, true);

                cam = new GameObject("__ScenarioPreviewCam").AddComponent<Camera>();
                cam.gameObject.hideFlags = HideFlags.HideAndDontSave;
                cam.enabled = false;
                cam.nearClipPlane = .03f;
                cam.farClipPlane = 120;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = d ? d.fogColor : Color.black;
                bool asyncBefore = ShaderUtil.allowAsyncCompilation;
                ShaderUtil.allowAsyncCompilation = false;
                foreach (var s in shots)
                {
                    cam.transform.position = s.pos;
                    cam.transform.LookAt(s.look);
                    cam.fieldOfView = s.fov;
                    var rt = RenderTexture.GetTemporary(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
                    var prev = RenderTexture.active;
                    var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                    try
                    {
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                        tex.Apply();
                        File.WriteAllBytes(Out + s.name + ".png", tex.EncodeToPNG());
                        sb.AppendLine("찍음 " + s.name);
                    }
                    finally
                    {
                        cam.targetTexture = null;
                        RenderTexture.active = prev;
                        RenderTexture.ReleaseTemporary(rt);
                        Object.DestroyImmediate(tex);
                    }
                }
                ShaderUtil.allowAsyncCompilation = asyncBefore;
                foreach (var hr in hidden) if (hr) hr.forceRenderingOff = false;
            }
            catch (Exception e) { sb.AppendLine("오류 " + e); }
            finally
            {
                if (cam) Object.DestroyImmediate(cam.gameObject);
                if (prevActive.IsValid() && prevActive.isLoaded) SceneManager.SetActiveScene(prevActive);
                EditorSceneManager.CloseScene(scn, true);
                if (envOpened) EditorSceneManager.CloseScene(env, true);
            }
        }
    }
}
