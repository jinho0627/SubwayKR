using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object = UnityEngine.Object;
using T = UnityEngine.Transform;
using V = UnityEngine.Vector3;
using M = UnityEngine.Material;
using static UnityEngine.Mathf;
public static partial class HanseongStation
{
    const string D = "Assets/Project_Subway/", SceneFile = D + "Scenes/Subway_Environment.unity", Source = "Assets/Train_ALL/Train_Scene.unity", Out = "Hanseong_Preview/";
    static readonly float[] stops = { -4.727f, 2.543f, 9.8376f };
    static readonly Dictionary<string, M> mats = new();
    static readonly Dictionary<string, Mesh> meshes = new();
    static readonly Dictionary<string, GameObject> prefabs = new();
    static readonly Dictionary<string, M> copies = new();
    static V P(float x, float y, float z) => new V(x, y, z);
    static Color C(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out Color c);
        return c;
    }
    static T Group(T parent, string name, float x = 0, float y = 0, float z = 0, float yaw = 0)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = P(x, y, z);
        t.localRotation = Quaternion.Euler(0, yaw, 0);
        return t;
    }
    static U Asset<U>(U obj, string path) where U : Object
    {
        U prev = AssetDatabase.LoadAssetAtPath<U>(D + path);
        obj.name = Path.GetFileNameWithoutExtension(path);
        if (prev)
        {
            if (prev is Mesh target && obj is Mesh source)
            {
                // Explicitly update the GPU buffers as well as the saved mesh on a rebuild.
                target.Clear(false);
                target.indexFormat = source.indexFormat;
                target.vertices = source.vertices;
                target.normals = source.normals;
                target.uv = source.uv;
                target.tangents = source.tangents;
                target.triangles = source.triangles;
                target.RecalculateBounds();
            }
            else
                EditorUtility.CopySerialized(obj, prev);
            EditorUtility.SetDirty(prev);
            Object.DestroyImmediate(obj);
            return prev;
        }
        AssetDatabase.CreateAsset(obj, D + path);
        return obj;
    }
    static M Mat(string n, string hex, float met = 0, float gloss = .32f, Texture tex = null, float glow = 0, float alpha = 1)
    {
        M m = new M(Shader.Find("Universal Render Pipeline/Lit"));
        Color c = C(hex);
        c.a = alpha;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Metallic", met);
        m.SetFloat("_Smoothness", gloss);
        if (tex)
            m.SetTexture("_BaseMap", tex);
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c.linear * glow);
            if (tex)
                m.SetTexture("_EmissionMap", tex);
        }
        if (alpha < 1)
        {
            m.SetFloat("_Surface", 1);
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", 5);
            m.SetFloat("_DstBlend", 10);
            m.SetFloat("_SrcBlendAlpha", 1);
            m.SetFloat("_DstBlendAlpha", 10);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3005;
        }
        return mats[n] = Asset(m, "Materials/" + n + ".mat");
    }
    static M WallMaterial(M glass)
    {
        string id = glass.name + "_Frame";
        if (copies.TryGetValue(id, out M existing))
            return existing;
        var m = new M(glass);
        m.SetFloat("_Cull", 0);
        m.SetFloat("_AlphaClip", 1);
        m.SetFloat("_Cutoff", .78f);
        m.SetFloat("_Surface", 0);
        m.SetFloat("_ZWrite", 1);
        m.SetFloat("_SrcBlend", 1);
        m.SetFloat("_DstBlend", 0);
        m.SetFloat("_SrcBlendAlpha", 1);
        m.SetFloat("_DstBlendAlpha", 0);
        m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "TransparentCutout");
        m.renderQueue = 2450;
        m.SetShaderPassEnabled("DepthOnly", true);
        m.SetShaderPassEnabled("DepthNormals", true);
        return copies[id] = Asset(m, "Materials/" + id + ".mat");
    }
    static M CarMat(M src)
    {
        if (!src || !src.name.Contains("_standardSurface1_"))
            return src;
        if (copies.TryGetValue(src.name, out M old))
            return old;
        string id = src.name.Split('_')[0] + src.name.Split('.')[1].Split(' ')[0];
        if (src.name.StartsWith("Train_Floor"))
            id = "Floor";
        M m = new M(src);
        var tex = src.GetTexture("_BaseMap") as Texture2D;
        bool seat = id == "Train1001", handle = id == "Turikawa1002", metal = id == "Train1010" || id == "Turikawa1001";
        bool panel = new[] { "Train1003", "Train1004", "Train1006", "Train1007", "renketu1001", "renketu1002", "Floor" }.Contains(id);
        if (tex && !redoMaps && File.Exists(D + "Textures/Car_" + id + ".png"))
        {
            var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(D + "Textures/Car_" + id + ".png");
            m.SetTexture("_BaseMap", saved);
            m.SetTexture("_MainTex", saved);
        }
        else if (tex && (seat || handle || metal || panel))
        {
            var tt = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tt.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(tex)));
            var px = tt.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                var a = px[i];
                float lum = (a.r * .25f + a.g * .6f + a.b * .15f);
                float l = lum;
                if (seat && a.g > a.b && a.g > a.r)
                {
                    l = 124 + (lum - 135) * .50f;
                    a = new Color32((byte)Clamp(l - 76, 15, 165), (byte)(l + 5), (byte)(l + 26), a.a);
                }
                else if (handle || metal || (panel && a.r >= a.b + 5 && a.r >= a.g - 3))
                {
                    l = handle ? (lum < 135 ? lum * .82f + 50 : lum * .7f + 94) : metal ? (lum * .7f + 85) : id == "Floor" ? lum * .88f + 24 : lum * .85f + 72;
                    l = Clamp(l, 3, 249);
                    a = new Color32((byte)(l - 2), (byte)l, (byte)(l + 1), a.a);
                }
                px[i] = a;
            }
            tt.SetPixels32(px);
            tt.Apply();
            string path = D + "Textures/Car_" + id + ".png";
            if (!File.Exists(path) || redoMaps)
                File.WriteAllBytes(path, tt.EncodeToPNG());
            Object.DestroyImmediate(tt);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            m.SetTexture("_BaseMap", map);
            m.SetTexture("_MainTex", map);
        }
        if (id == "Train1004" || id == "Train1005")
        {
            m.renderQueue = 2998;
            m.SetFloat("_Cull", 0);
        }
        if (panel || id.StartsWith("renketu"))
            m.SetFloat("_Cull", 0);
        m.SetFloat("_Smoothness", seat ? .16f : id == "Floor" ? .31f : metal ? .64f : .41f);
        m.SetFloat("_Metallic", metal ? .42f : id == "Train1005" || id == "renketu1003" ? .32f : 0);
        if (id == "Train1009")
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(1.35f, 1.39f, 1.42f));
        }
        return copies[src.name] = Asset(m, "Materials/Car_" + id + ".mat");
    }
    const bool redoMaps = false;
    static void LightAt(T parent, float x, float y, float z, float power, float range, string col = "FFFDF8")
    {
        var l = Group(parent, "Ceiling light", x, y, z).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = power;
        l.color = C(col);
        l.shadows = LightShadows.None;
    }
    static void Write(string s)
    {
        File.AppendAllText(Out + "Build.txt", s + "\n");
    }
    static void Save()
    {
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), SceneFile))
            throw new Exception("Save failed");
    }
    [MenuItem("Tools/Hanseong/Rebuild generated environment")]
    static void Manual()
    {
        if (EditorUtility.DisplayDialog("한성역", "생성한 작업 씬과 프리팹을 원본 기준으로 다시 만듭니다. 기존 작업 씬을 백업한 뒤 진행하세요.", "다시 만들기", "취소"))
            Build();
    }
    static void Build()
    {
        Directory.CreateDirectory(Out);
        File.WriteAllText(Out + "Build.txt", DateTime.Now.ToString() + "\n");
        try
        {
            var s = SceneManager.GetActiveScene();
            if (s.isDirty || SceneManager.sceneCount != 1 || EditorApplication.isPlaying || (s.path != Source && s.path != SceneFile))
                throw new Exception("Open a saved Train_Scene or Subway_Environment in edit mode.");
            if (!File.Exists(Source))
                throw new Exception("Train_Scene missing");
            if (File.Exists(SceneFile))
                File.Copy(SceneFile, "Library/HanseongBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity", false);
            foreach (var dir in new[] { "Scenes", "Materials", "Textures", "Meshes", "Prefabs" })
                Directory.CreateDirectory(D + dir);
            AssetDatabase.Refresh();
            mats.Clear();
            meshes.Clear();
            copies.Clear();
            prefabs.Clear();
            if (s.path != Source)
                s = EditorSceneManager.OpenScene(Source);
            var roots = s.GetRootGameObjects();
            var work = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(work);
            var car = Group(null, "01  Train | Original geometry");
            foreach (var g in roots.Where(o => new[] { "Train_GP", "Cube", "Cube (1)", "renketu", "renketu (1)" }.Contains(o.name)))
            {
                var clone = Object.Instantiate(g, car, true);
                clone.name = g.name;
            }
            EditorSceneManager.CloseScene(s, true);
            var renderers = car.GetComponentsInChildren<MeshRenderer>(true);
            Write("Train meshes: " + renderers.Length);
            foreach (var r in renderers)
            {
                if (r.name == "polySurface1240" || r.name == "polySurface1310")
                    Write("Train door " + r.name + " " + r.bounds.center.ToString("F5") + " " + r.bounds.size.ToString("F5"));
                r.sharedMaterials = r.sharedMaterials.Select(CarMat).Select(m => m && r.bounds.size.x > .08f && (m.name == "Car_Train1004" || m.name == "Car_Train1005") ? WallMaterial(m) : m).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = C("9FA6AF");
            RenderSettings.fog = false;
            var lights = Group(null, "05  Lighting");
            var sun = Group(lights, "Diffuse key").gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(54, 32, 0);
            sun.intensity = .405f;
            sun.shadows = LightShadows.None;
            RenderSettings.sun = sun;
            for (float z = -9; z < 16; z += 3.25f)
                LightAt(lights, 13.25f, 2.62f, z, 1.53f, 4.35f);
            cam = Group(null, "Main Camera").gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.useOcclusionCulling = false;
            cam.nearClipPlane = .035f;
            cam.farClipPlane = 75;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = C("162231");
            Pose(P(13.26f, 1.55f, 4.9f), P(13.34f, 1.36f, 13), 66);
            Save();
            Write("Car saved");
            Finish(car, lights);
            Save();
            Write("Environment saved");
            EditorSceneManager.OpenScene(SceneFile);
            cam = Camera.main;
            var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Write("Reopened " + SceneFile + " | renders " + rs.Length + " missing materials " + rs.Count(r => r.sharedMaterials.Any(m => !m || !m.shader || m.shader.name.Contains("Error"))) + " invalid meshes " + rs.Count(r => !r.GetComponent<MeshFilter>() || !r.GetComponent<MeshFilter>().sharedMesh));
            if (SceneView.lastActiveSceneView != null)
            {
                var v = SceneView.lastActiveSceneView;
                v.LookAtDirect(cam.transform.position + cam.transform.forward * 3, cam.transform.rotation, 1.5f);
                v.Repaint();
            }
            Audit();
            EditorApplication.update += Once;
        }
        catch (Exception e) { Write(e.ToString()); Debug.LogException(e); }
    }
    static Camera cam; static void Once()
    {
        EditorApplication.update -= Once;
        Capture();
    }
    static void Pose(V a, V b, float fov)
    {
        cam.transform.position = a;
        cam.transform.LookAt(b);
        cam.fieldOfView = fov;
    }
    static void Shot(string name, V a, V b, float fov = 58)
    {
        Pose(a, b, fov);
        var rt = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
        var active = RenderTexture.active;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            t.Apply();
            File.WriteAllBytes(Out + name + ".png", t.EncodeToPNG());
        }
        finally { cam.targetTexture = null; RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
    }
    [MenuItem("Tools/Hanseong/Capture views")]
    static void Capture()
    {
        if (SceneManager.GetActiveScene().path != SceneFile)
            return;
        Directory.CreateDirectory(Out);
        var original = Camera.main;
        cam = Object.Instantiate(original);
        cam.enabled = false;
        cam.useOcclusionCulling = false;
        bool asyncBefore = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        try
        {
            Shot("07_CabinWide", P(13.28f, 1.57f, 4.6f), P(13.26f, 1.34f, 13.5f), 69);
            Shot("02_End", P(13.21f, 1.36f, 13.77f), P(13.27f, 1.19f, 15.95f), 61);
            Shot("03_Door", P(13.26f, 1.38f, 2.55f), P(14.9f, 1.18f, 2.55f), 79);
            MoreViews();
            Write("Capture complete");
        }
        catch (Exception e) { Write(e.ToString()); Debug.LogException(e); }
        finally { ShaderUtil.allowAsyncCompilation = asyncBefore; Object.DestroyImmediate(cam.gameObject); cam = original; }
    }
}






