using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SubwayVR.Scenarios.EditorTools
{
    /// <summary>시나리오용 텍스처·재질·표지판 이미지 생성 도우미.</summary>
    static class ScenarioAssets
    {
        public const string Root = "Assets/Project_Subway/Scenarios/";
        /// <summary>생성 파일 저장 위치 (프롭 빌더는 Props 폴더로 바꿔서 사용).</summary>
        public static string Out = Root;
        const int SignLayer = 31;

        public static void EnsureFolders()
        {
            foreach (var d in new[] { "", "Materials", "Textures", "Textures/Signs", "Meshes", "Prefabs", "Scenes", "Definitions" })
                Directory.CreateDirectory(Out + d);
            AssetDatabase.Refresh();
        }

        // ---------- 텍스처 ----------
        public static Texture2D ParticleTexture(string name, bool cloudy)
        {
            string path = Out + "Textures/" + name + ".png";
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(1 - r);
                    a = a * a * (3 - 2 * a);
                    if (cloudy)
                    {
                        float nz = 0, amp = .5f, f = 3;
                        for (int o = 0; o < 4; o++) { nz += amp * Mathf.PerlinNoise(x / (float)n * f + 17, y / (float)n * f + 31); amp *= .5f; f *= 2; }
                        a *= Mathf.Clamp01(.35f + nz * 1.1f);
                    }
                    byte b = (byte)(a * 255);
                    px[y * n + x] = new Color32(255, 255, 255, b);
                }
            t.SetPixels32(px);
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- 재질 ----------
        static Material Save(Material m, string name)
        {
            string path = Out + "Materials/" + name + ".mat";
            var prev = AssetDatabase.LoadAssetAtPath<Material>(path);
            m.name = name;
            if (prev)
            {
                EditorUtility.CopySerialized(m, prev);
                Object.DestroyImmediate(m);
                EditorUtility.SetDirty(prev);
                return prev;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static Material Particle(string name, Texture2D tex, Color col, bool additive)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = new Material(sh);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", 1);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_Cull", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            return Save(m, name);
        }

        public static Material Lit(string name, Color col, float metal = 0, float smooth = .3f, float glow = 0, Texture2D tex = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", smooth);
            if (tex) m.SetTexture("_BaseMap", tex);
            if (glow > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", (tex ? Color.white : col) * glow);
                if (tex) m.SetTexture("_EmissionMap", tex);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return Save(m, name);
        }

        /// <summary>환경 쪽 재질을 그대로 쓰고, 없으면 대체 재질을 만든다.</summary>
        public static Material Env(string name, Color fallback)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project_Subway/Materials/" + name + ".mat");
            return m ? m : Lit("Fallback_" + name, fallback);
        }

        // ---------- 표지판 이미지 (OS 한글 글꼴로 렌더 후 PNG 저장) ----------
        static Font font;
        public static Texture2D Sign(string file, string text, Color fg, Color bg, int w = 512, int h = 160, int size = 72, bool border = false, TextAnchor align = TextAnchor.MiddleCenter)
        {
            string path = Out + "Textures/Signs/" + file + ".png";
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic Bold", "Malgun Gothic", "맑은 고딕", "Noto Sans KR", "Arial" }, size);

            var root = new GameObject("__SignBake");
            root.hideFlags = HideFlags.HideAndDontSave;
            root.transform.position = new Vector3(0, -5000, 0);
            root.layer = SignLayer;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)root.transform).sizeDelta = new Vector2(w, h);

            var back = new GameObject("bg", typeof(RectTransform)) { layer = SignLayer };
            back.transform.SetParent(root.transform, false);
            var br = (RectTransform)back.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            back.AddComponent<Image>().color = border ? fg : bg;
            if (border)
            {
                var inner = new GameObject("inner", typeof(RectTransform)) { layer = SignLayer };
                inner.transform.SetParent(root.transform, false);
                var ir = (RectTransform)inner.transform; ir.anchorMin = Vector2.zero; ir.anchorMax = Vector2.one; ir.offsetMin = new Vector2(8, 8); ir.offsetMax = new Vector2(-8, -8);
                inner.AddComponent<Image>().color = bg;
            }
            var label = new GameObject("text", typeof(RectTransform)) { layer = SignLayer };
            label.transform.SetParent(root.transform, false);
            var lr = (RectTransform)label.transform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = new Vector2(16, 6); lr.offsetMax = new Vector2(-16, -6);
            var t = label.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = fg;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = size;

            var camGo = new GameObject("__SignCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = h / 2f;
            cam.transform.position = root.transform.position + new Vector3(0, 0, -10);
            cam.nearClipPlane = .1f; cam.farClipPlane = 50;
            cam.cullingMask = 1 << SignLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            cam.enabled = false;

            Canvas.ForceUpdateCanvases();
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            var prev = RenderTexture.active;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(root);
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Material SignMaterial(string file, string text, Color fg, Color bg, float glow, int w = 512, int h = 160, bool border = false, int size = 72, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var tex = Sign(file, text, fg, bg, w, h, size, border, align);
            return Lit("Sign_" + file, Color.white, 0, .25f, glow, tex);
        }
    }
}
