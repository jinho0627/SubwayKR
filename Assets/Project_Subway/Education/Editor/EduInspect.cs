// 개발 보조용 검사 도구: 열린 씬의 계층·컴포넌트·위치를 텍스트로 남긴다. 게임 동작과 무관.
// 인자는 Temp/ClaudeBridge/arg.txt 에서 읽는다.
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubwayEdu.EditorTools
{
    public static class EduInspect
    {
        const string ArgFile = "Temp/ClaudeBridge/arg.txt";
        static string Arg => File.Exists(ArgFile) ? File.ReadAllText(ArgFile).Trim() : "";

        // arg: "depth|filter"  (filter 이 비면 전체)
        public static string Dump()
        {
            var parts = Arg.Split('|');
            int depth = parts.Length > 0 && int.TryParse(parts[0], out var d) ? d : 2;
            string filter = parts.Length > 1 ? parts[1] : "";
            var sb = new StringBuilder();
            sb.AppendLine("scene " + SceneManager.GetActiveScene().path);
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (filter != "")
                {
                    foreach (var t in g.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains(filter)))
                        Write(sb, t, 0, depth, true);
                }
                else Write(sb, g.transform, 0, depth, false);
            }
            File.WriteAllText("Temp/ClaudeBridge/dump.txt", sb.ToString());
            return "lines " + sb.ToString().Split('\n').Length;
        }

        // 발광(Emission) 재질 목록: 재질 이름, 색, 쓰는 렌더러 수와 예시 경로
        public static string Emissive()
        {
            var sb = new StringBuilder();
            var map = new System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<string>>();
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!m || !m.HasProperty("_EmissionColor")) continue;
                        var c = m.GetColor("_EmissionColor");
                        if (c.maxColorComponent < .01f || !m.IsKeywordEnabled("_EMISSION")) continue;
                        if (!map.TryGetValue(m, out var l)) map[m] = l = new System.Collections.Generic.List<string>();
                        l.Add(GetPath(r.transform));
                    }
            foreach (var kv in map)
                sb.AppendLine($"{kv.Key.name} [{AssetDatabase.GetAssetPath(kv.Key)}] e={kv.Key.GetColor("_EmissionColor")} n={kv.Value.Count} ex={kv.Value[0]}");
            File.WriteAllText("Temp/ClaudeBridge/dump.txt", sb.ToString());
            return "ok";
        }

        // arg: "depth|prefabPath;prefabPath..."
        public static string DumpPrefab()
        {
            var parts = Arg.Split('|');
            int depth = int.Parse(parts[0]);
            var sb = new StringBuilder();
            foreach (var path in parts[1].Split(';'))
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                sb.AppendLine("== " + path);
                Write(sb, root.transform, 0, depth, false);
                PrefabUtility.UnloadPrefabContents(root);
            }
            File.WriteAllText("Temp/ClaudeBridge/dump.txt", sb.ToString());
            return "ok";
        }

        static void Write(StringBuilder sb, Transform t, int level, int max, bool path)
        {
            var comps = string.Join(",", t.GetComponents<Component>().Where(c => c && !(c is Transform)).Select(c => c.GetType().Name));
            var missing = t.GetComponents<Component>().Count(c => c == null);
            string name = path ? GetPath(t) : t.name;
            var r = t.GetComponent<Renderer>();
            string b = r ? $" bounds c{r.bounds.center:F2} s{r.bounds.size:F2}" : "";
            string pf = PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject) == t.gameObject
                ? " [prefab " + Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject))) + "]" : "";
            sb.AppendLine($"{new string(' ', level * 2)}{(t.gameObject.activeSelf ? "" : "(off) ")}{name} p{t.position:F2} r{t.eulerAngles:F0} ch{t.childCount}{pf} [{comps}]{(missing > 0 ? " MISSING " + missing : "")}{b}");
            if (level >= max) return;
            foreach (Transform c in t) Write(sb, c, level + 1, max, false);
        }

        static string GetPath(Transform t) => t.parent ? GetPath(t.parent) + "/" + t.name : t.name;
        public static string Ray()
        {
            var a = System.IO.File.ReadAllText("Temp/ClaudeBridge/arg.txt").Split('|');
            UnityEngine.Vector3 V(string s) { var p = s.Split(','); return new UnityEngine.Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); }
            UnityEngine.Physics.SyncTransforms();
            return UnityEngine.Physics.Raycast(V(a[0]), V(a[1]), out var h, 50) ? $"hit {h.collider.name} at {h.point}" : "no hit";
        }    // 검수용: 마개를 뺀 상태의 마스크만 임시 프리팹으로 저장 (촬영 후 삭제)
        public static string MaskNoCapsPreview()
        {
            const string src = "Assets/Project_Subway/Education/Prefabs/EscapeMask_Training.prefab", dst = "Assets/Project_Subway/Education/Prefabs/_Preview_MaskNoCaps.prefab";
            var g = UnityEditor.PrefabUtility.LoadPrefabContents(src);
            foreach (var n in new[] { "FrontCap", "BackCap" }) { var t = g.transform.Find(n); if (t) UnityEngine.Object.DestroyImmediate(t.gameObject); }
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(g, dst);
            UnityEditor.PrefabUtility.UnloadPrefabContents(g);
            return dst;
        }}
}
