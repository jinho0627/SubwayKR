using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

static class SubwayVRDiagnose
{
    static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;

    [MenuItem("Tools/SubwayVR/진단: 출입문 주변 오브젝트 목록")]
    public static string DumpDoors()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine("Scene " + scene.path);
        foreach (var g in scene.GetRootGameObjects()) sb.AppendLine("ROOT " + g.name + " children=" + g.transform.childCount);
        var rs = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToArray();
        foreach (float z in new[] { -4.727f, 2.543f, 9.8376f })
        {
            sb.AppendLine("=== stop z=" + z);
            foreach (var r in rs.Where(r => r.bounds.center.x > 14.3f && r.bounds.center.x < 15.6f && Mathf.Abs(r.bounds.center.z - z) < 1.0f && r.bounds.center.y > .3f && r.bounds.size.y > .8f))
                sb.AppendLine($"{Path(r.transform)} c={r.bounds.center:F3} s={r.bounds.size:F3} static={r.gameObject.isStatic} col={(r.GetComponent<Collider>() ? r.GetComponent<Collider>().GetType().Name : "-")}");
        }
        sb.AppendLine("=== named");
        foreach (var t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)))
            if (new[] { "SeatCock", "EmergencyDial", "PlatformScreenDoors", "DoorLeft", "DoorRight", "EmergencyLightCabinet", "PanelPivot", "Lamp_01", "Lamp_02", "Lamp_03", "Exit stair", "Upper landing", "Main Camera", "Granite tiles", "Train_Floor (1)" }.Contains(t.name))
                sb.AppendLine($"{Path(t)} pos={t.position:F3} rot={t.eulerAngles:F1} static={t.gameObject.isStatic}");
        var cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in cams) sb.AppendLine("CAM " + Path(c.transform) + " " + c.transform.position);
        File.WriteAllText("Temp/ClaudeBridge/doors.txt", sb.ToString());
        return "written";
    }

    public static string Bounds()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
            foreach (Transform c in root.transform)
            {
                var rs = c.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var cols = c.GetComponentsInChildren<Collider>(true);
                sb.AppendLine($"{root.name}/{c.name} min={b.min:F2} max={b.max:F2} renderers={rs.Length} colliders={cols.Length} ({string.Join(",", cols.GroupBy(x => x.GetType().Name).Select(g => g.Key + ":" + g.Count()))})");
            }
        foreach (var r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).Where(r => r.name.StartsWith("Train_Floor") || r.name == "Granite tiles" || r.name.StartsWith("Step ") || r.name == "Upper landing" || r.name == "Apron"))
            sb.AppendLine($"{Path(r.transform)} min={r.bounds.min:F3} max={r.bounds.max:F3} col={(r.GetComponent<Collider>() ? r.GetComponent<Collider>().GetType().Name : "-")}");
        File.WriteAllText("Temp/ClaudeBridge/bounds.txt", sb.ToString());
        return "ok";
    }

    public const string EscapeScene = "Assets/Project_Subway/Scenes/Escape_Basic.unity";
    public const string SourceScene = "Assets/Project_Subway/Scenes/Subway_Environment_Revision.unity";

    public static string PrepareScene()
    {
        if (SceneManager.GetActiveScene().isDirty) return "active scene has unsaved changes: " + SceneManager.GetActiveScene().path;
        if (!File.Exists(EscapeScene)) AssetDatabase.CopyAsset(SourceScene, EscapeScene);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(EscapeScene);
        return "opened " + EscapeScene;
    }

    [MenuItem("Tools/SubwayVR/XRI 샘플 가져오기 (Starter Assets + Simulator)")]
    public static string ImportSamples()
    {
        var sb = new StringBuilder();
        foreach (var s in Sample.FindByPackage("com.unity.xr.interaction.toolkit", null))
        {
            sb.AppendLine(s.displayName + " imported=" + s.isImported + " path=" + s.importPath);
            if ((s.displayName == "Starter Assets" || s.displayName == "XR Interaction Simulator") && !s.isImported)
                sb.AppendLine("  import -> " + s.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports));
        }
        return sb.ToString();
    }
}
