using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SubwayEdu.EditorTools
{
    /// <summary>
    /// 한글 글자 깨짐 방지: Noto Sans KR(.ttf)로 TextMeshPro SDF 글꼴(동적, 여러 장 아틀라스)을 만들어 모든 안내 글자에 쓴다.
    /// SDF는 크기·거리와 상관없이 선명하고, 필요한 글자만 실행 중에 아틀라스에 추가된다.
    /// </summary>
    public static class EduFont
    {
        const string TtfPath = "Assets/Project_Subway/VR/Resources/Fonts/NotoSansKR.ttf";
        const string Dir = "Assets/Project_Subway/Education/Fonts";
        const string AssetPath = Dir + "/NotoSansKR SDF.asset";
        const string OverlayMatPath = Dir + "/NotoSansKR SDF - HudOverlay.mat";

        /// <summary>한글을 글자 단위가 아니라 띄어쓰기 단위로 줄바꿈 (TMP Settings).</summary>
        public static void HangulWordWrap()
        {
            var s = TMP_Settings.instance; if (!s) return;
            var so = new SerializedObject(s);
            var p = so.FindProperty("m_UseModernHangulLineBreakingRules");
            if (p != null && !p.boolValue) { p.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); }
        }

        public static TMP_FontAsset Get()
        {
            HangulWordWrap();
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (fa) return fa;
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Project_Subway/Education", "Fonts");
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
            fa = TMP_FontAsset.CreateFontAsset(ttf, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            fa.name = "NotoSansKR SDF";
            AssetDatabase.CreateAsset(fa, AssetPath);
            foreach (var tex in fa.atlasTextures) { tex.name = "NotoSansKR SDF Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
            fa.material.name = "NotoSansKR SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            // 자주 쓰는 글자는 미리 넣어 둔다 (안내 문장에 나오는 글자)
            fa.TryAddCharacters(Preload(), out _);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        /// <summary>벽·문 뒤로 숨지 않는 HUD용 재질 (TextMeshPro Overlay 셰이더).</summary>
        public static Material Overlay()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(OverlayMatPath);
            if (m) return m;
            var fa = Get();
            m = new Material(fa.material) { name = "NotoSansKR SDF - HudOverlay" };
            var sh = Shader.Find("TextMeshPro/Distance Field Overlay");
            if (sh) m.shader = sh;
            AssetDatabase.CreateAsset(m, OverlayMatPath);
            return m;
        }

        static string Preload()
        {
            var sb = new System.Text.StringBuilder(" 0123456789.,:;!?()[]·→←↑↓-~/%+'\"※●○✓");
            foreach (var path in new[] { "Assets/Project_Subway/Education/Scripts", "Assets/Project_Subway/Education/Editor" })
                foreach (var f in System.IO.Directory.GetFiles(path, "*.cs"))
                    foreach (var ch in System.IO.File.ReadAllText(f))
                        if (ch >= 0xAC00 && ch <= 0xD7A3) sb.Append(ch);
            return sb.ToString();
        }
    }
}