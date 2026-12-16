using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object = UnityEngine.Object;
using T = UnityEngine.Transform;
using V = UnityEngine.Vector3;
using M = UnityEngine.Material;
using static UnityEngine.Mathf;
public static partial class CarriageRevision
{
    static T equip;
    static Scene work;
    static IEnumerable<U> Objects<U>() where U : Component => work.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<U>(true));
    static void Log(string msg) => File.AppendAllText(Out + "Audit.txt", msg + "\n");
    static void Palette()
    {
        meshes.Clear();
        prefabs.Clear();
        mats.Clear();
        foreach (string dir in new[] { "Prefabs", "Meshes", "Materials" })
            Directory.CreateDirectory(D + dir);
        AssetDatabase.Refresh();
        foreach (string path in Directory.GetFiles(Base + "Materials", "*.mat"))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            mats[name] = AssetDatabase.LoadAssetAtPath<M>(Base + "Materials/" + name + ".mat");
        }
        foreach (string path in Directory.GetFiles(D + "Labels", "*.png"))
        {
            string n = Path.GetFileNameWithoutExtension(path);
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(D + "Labels/" + n + ".png");
            if (!map)
                throw new Exception("Label missing: " + n);
            Mat("Sign_" + n, "FFFFFF", 0, .21f, map, .075f);
        }
        var paint = Mat("CabinEnamel", "DADFE1", .055f, .31f);
        paint.SetTexture("_BumpMap", mats["Porcelain"].GetTexture("_BumpMap"));
        paint.SetFloat("_BumpScale", .35f);
        paint.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(paint);
        Mat("Copper", "A05F40", .36f, .38f);
    }
    [MenuItem("Tools/Hanseong/Rebuild carriage revision")]
    static void Rebuild()
    {
        if (EditorUtility.DisplayDialog("객차 수정본", "기존 완성 씬에서 수정본과 수정용 프리팹을 다시 만듭니다. 수정본을 직접 편집했다면 먼저 복사해 두세요.", "생성", "취소"))
            Generate(false);
    }
    static void Generate(bool one)
    {
        var active = SceneManager.GetActiveScene();
        Directory.CreateDirectory(Out);
        File.WriteAllText(Out + "Audit.txt", DateTime.Now + "\n");
        Log("User scene " + active.path + " dirty=" + active.isDirty);
        string tmp = "";
        try
        {
            if (EditorApplication.isPlaying || SceneManager.GetSceneByPath(SceneFile).isLoaded)
                throw new Exception("Close the revision before rebuilding.");
            if (File.Exists(SceneFile))
                File.Copy(SceneFile, "Library/RevisionBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
            Palette();
            tmp = AssetDatabase.GenerateUniqueAssetPath(D + "Stage.unity");
            if (!AssetDatabase.CopyAsset(Source, tmp))
                throw new Exception("Staging failed");
            work = EditorSceneManager.OpenScene(tmp, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(work);
            var kit = Objects<T>().Single(t => t.name == "Emergency equipment");
            foreach (var g in Objects<T>().Where(t => t.parent == kit && (t.name == "DoorCock" || t.name == "ExtinguisherStation")).ToArray())
                Object.DestroyImmediate(g.gameObject);
            equip = Group(kit, "Revised fittings");
            equip.SetPositionAndRotation(V.zero, Quaternion.identity);
            if ((equip.lossyScale - V.one).sqrMagnitude > .0001f)
                throw new Exception("Unexpected parent scale");
            Lower();
            Upper();
            Tank();
            Log("Prefabs ready");
            CutSeatEnd(stops[1], 2);
            if (!one)
            {
                CutSeatEnd(stops[0], 1);
                CutSeatEnd(stops[2], 3);
            }
            SeatBay();
            foreach (var obj in meshes.Values)
                AssetDatabase.SaveAssetIfDirty(obj);
            foreach (var mat in mats.Values.Where(m => AssetDatabase.GetAssetPath(m).StartsWith(D)))
                AssetDatabase.SaveAssetIfDirty(mat);
            if (!EditorSceneManager.SaveScene(work, SceneFile, true))
                throw new Exception("Save failed");
            Log("Saved " + SceneFile);
            EditorSceneManager.CloseScene(work, true);
            work = EditorSceneManager.OpenScene(SceneFile, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(work);
            Audit(one ? 1 : 3);
            Capture();
            Log("Capture complete");
        }
        catch (Exception ex) { Log(ex.ToString()); Debug.LogException(ex); }
        finally
        {
            if (active.IsValid() && active.isLoaded)
                SceneManager.SetActiveScene(active);
            if (work.IsValid() && work.isLoaded && work != active && (work.path == tmp || work.path == SceneFile))
                EditorSceneManager.CloseScene(work, true);
            if (tmp.StartsWith(D + "Stage") && File.Exists(tmp))
                AssetDatabase.DeleteAsset(tmp);
            Log("Restored " + active.path + " dirty=" + active.isDirty);
        }
    }
    static void Audit(int count)
    {
        var all = Objects<T>().ToArray();
        Log("Reopened " + work.path + " dirty=" + work.isDirty);
        foreach (var n in new[] { "SeatCock", "ArrowPlate", "EmergencyDial", "LeverPivot", "HingePivot", "HandlePivot", "CoverPivot", "RecessedExtinguisher", "Extinguisher", "RetainingStrap", "EmergencyIntercom", "PlatformScreenDoors", "DoorCock", "ExtinguisherStation" })
        {
            int actual = all.Count(o => o.name == n && (n != "CoverPivot" || o.parent.name == "EmergencyDial"));
            Log(n + " " + actual);
            if (actual != (n == "DoorCock" || n == "ExtinguisherStation" ? 0 : n == "PlatformScreenDoors" ? 3 : n == "Extinguisher" || n == "RetainingStrap" || n == "EmergencyIntercom" || n == "RecessedExtinguisher" ? 1 : count))
                throw new Exception("Count " + n);
        }
        Log("Missing scripts " + all.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));
        Log("Missing meshes/materials " + Objects<MeshRenderer>().Count(r => !r.GetComponent<MeshFilter>().sharedMesh || r.sharedMaterials.Any(m => !m || !m.shader || m.shader.name.Contains("Error"))));
        foreach (var t in all.Where(o => new[] { "SeatCock", "ArrowPlate", "EmergencyDial", "RecessedExtinguisher" }.Contains(o.name)))
            Log(t.position.ToString("F4") + " " + PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject));
        var cabinet = all.Single(t => t.name == "RecessedExtinguisher");
        var fire = all.Single(t => t.name == "Extinguisher");
        var bounds = fire.GetComponentsInChildren<MeshRenderer>().Select(m => m.bounds).ToArray();
        Log("Extinguisher extents inside wall " + (bounds.Min(b => b.min.z) - cabinet.position.z).ToString("F3") + " to " + (bounds.Max(b => b.max.z) - cabinet.position.z).ToString("F3") + " m");
        foreach (string part in new[] { "Lever", "SafetyPin", "Hose", "Nozzle", "GripAnchor" })
            if (!fire.GetComponentsInChildren<T>().Any(t => t.name == part))
                throw new Exception("Missing part " + part);
        var approach = new Bounds(P(14.29f,.45f,15.65f),P(.365f,.64f,.79f));
        var blockers = Objects<Collider>().Where(c => c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger && !c.transform.IsChildOf(cabinet) && c.bounds.Intersects(approach));
        Log("Access area external collider bounds: " + string.Join(", ",blockers.Select(c=>c.name+" "+c.bounds.ToString())));
        Log("Access area blocker count " + blockers.Count());
        Log("Hidden end seat " + all.Count(t => t.name == "polySurface1167" && !t.gameObject.activeSelf));
        Log("Closed pivots " + all.Count(t => new[] { "HingePivot", "CoverPivot", "HandlePivot", "LeverPivot" }.Contains(t.name) && (t.name != "CoverPivot" || t.parent.name == "EmergencyDial") && Quaternion.Angle(t.localRotation, Quaternion.identity) < .001f));
    }
    static void Capture()
    {
        var mask = EditorSceneManager.CalculateAvailableSceneCullingMask();
        EditorSceneManager.SetSceneCullingMask(work, mask);
        cam = Object.Instantiate(Objects<Camera>().Single());
        cam.enabled = false;
        cam.overrideSceneCullingMask = mask;
        cam.useOcclusionCulling = false;
        var async = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        T near(string id) => Objects<T>().Where(t => t.name == id).OrderBy(t => Abs(t.position.z - 3.6f)).First();
        var low = near("HingePivot");
        var cover = near("CoverPivot");
        var dial = near("HandlePivot");
        try
        {
            void SceneViewShot() => Shot("01_Door", P(13.055f, 1.29f, 1.79f), P(14.76f, 1.159f, 2.897f), 69);
            SceneViewShot();
            Shot("02_SeatSide", P(13.978f, .585f, 2.89f), P(14.48f, .267f, 3.69f), 49);
            void CockShot(string n) => Shot(n, P(14.303f, .312f, 3.081f), P(14.404f, .226f, 3.736f), 40);
            CockShot("03_CockClosed");
            low.localRotation = Quaternion.Euler(113, 0, 0);
            CockShot("04_CockInside");
            low.localRotation = Quaternion.identity;
            Shot("05_Upper", P(13.85f, 1.765f, 3.345f), P(14.714f, 1.783f, 3.539f), 53);
            cover.localRotation = Quaternion.Euler(117, 0, 0);
            void DialShot(string n) => Shot(n, P(14.116f, 1.529f, 3.447f), P(14.69f, 1.61f, 3.536f), 40);
            DialShot("06_Dial");
            dial.localRotation = Quaternion.Euler(0, 0, -90);
            DialShot("07_DialTurned");
            dial.localRotation = cover.localRotation = Quaternion.identity;
            Shot("08_Bay", P(13.35f, 1.17f, 13.99f), P(14.18f, .77f, 15.90f), 62);
            Shot("09_Tank", P(13.84f, .67f, 14.90f), P(14.29f, .54f, 15.95f), 62);
            Shot("10_End", P(13.229f, 1.337f, 13.49f), P(13.426f, 1.112f, 15.93f), 60);
            Shot("16_SeatEnd", P(13.54f, 1.24f, 15.436f), P(14.48f, .416f, 15.497f), 68);
            Shot("11_Platform", P(17.23f, 1.58f, -1.93f), P(17.835f, 1.47f, 4.23f), 70);
            Shot("12_Cabin", P(13.28f, 1.57f, 4.6f), P(13.26f, 1.34f, 13.5f), 69);
            foreach (int k in new[] { 0, 2 })
                Shot("13" + k + "_Side", P(13.86f, .88f, stops[k] - .46f), P(14.606f, .876f, stops[k] + 1.147f), 82);
            Shot("14_Profile", P(13.717f, .242f, 3.367f), P(14.423f, .206f, 3.766f), 47);
            Shot("15_Clearance", P(13.30f, .76f, 15.02f), P(14.22f, .54f, 15.90f), 63);
            SceneViewShot();
        }
        finally { low.localRotation = cover.localRotation = dial.localRotation = Quaternion.identity; ShaderUtil.allowAsyncCompilation = async; Object.DestroyImmediate(cam.gameObject); }
    }
}





