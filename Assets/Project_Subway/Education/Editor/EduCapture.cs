// 개발 보조용: 지정 위치에서 씬을 렌더링해 PNG로 저장한다. 게임 동작과 무관.
// arg: "x,y,z|pitch,yaw|fov|파일이름"  또는 "game|파일이름"(플레이 중 XR 카메라 기준)
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SubwayEdu.EditorTools
{
    public static class EduCapture
    {
        const string ArgFile = "Temp/ClaudeBridge/arg.txt";
        public const string OutDir = "Temp/ClaudeBridge/shots/";

        public static string Shot()
        {
            string arg = File.Exists(ArgFile) ? File.ReadAllText(ArgFile).Trim() : "";
            var p = arg.Split('|');
            Directory.CreateDirectory(OutDir);
            Camera src = null;
            Vector3 pos; Quaternion rot; float fov = 75; string file;
            if (p[0] == "game")
            {
                src = Camera.main;
                if (!src) return "no main camera";
                pos = src.transform.position; rot = src.transform.rotation; fov = p.Length > 2 ? float.Parse(p[2]) : 90; file = p[1];
            }
            else
            {
                pos = V(p[0]);
                var a = V2(p[1]);
                rot = Quaternion.Euler(a.x, a.y, 0);
                fov = float.Parse(p[2]);
                file = p[3];
            }
            var go = new GameObject("__EduCaptureCam");
            go.hideFlags = HideFlags.HideAndDontSave;
            var cam = go.AddComponent<Camera>();
            if (src) { cam.CopyFrom(src); cam.stereoTargetEye = StereoTargetEyeMask.None; }
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
            cam.nearClipPlane = .02f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(OutDir + file + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            return "saved " + OutDir + file + ".png";
        }

        // arg: "프리팹경로|파일이름|yaw" — 열린 씬의 승강장 밝은 곳에 잠시 놓고 찍은 뒤 지운다 (씬은 저장하지 않음)
        public static string ShotPrefab()
        {
            var p = File.ReadAllText(ArgFile).Trim().Split('|');
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p[0]);
            if (!prefab) return "no prefab";
            var g = (GameObject)Object.Instantiate(prefab);
            var at = new Vector3(17f, 1.3f, -2f);
            g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, float.Parse(p[2]), 0));
            var b = new Bounds(at, Vector3.zero);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            float d = Mathf.Min(b.extents.magnitude * 2.6f + .1f, 1.6f);
            var lightGo = new GameObject("__EduCaptureLight"); var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.range = 3; l.intensity = 2;
            lightGo.transform.position = b.center + new Vector3(.3f, .4f, -.6f);
            File.WriteAllText(ArgFile, $"{b.center.x},{b.center.y + d * .12f},{b.center.z - d}|7,0|40|{p[1]}");
            var res = Shot();
            Object.DestroyImmediate(g);
            Object.DestroyImmediate(lightGo);
            return res;
        }

        static Vector3 V(string s) { var a = s.Split(','); return new Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2])); }
        static Vector2 V2(string s) { var a = s.Split(','); return new Vector2(float.Parse(a[0]), float.Parse(a[1])); }
    }
}
