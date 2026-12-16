using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SubwayVR.Scenarios.EditorTools
{
    /// <summary>상자·판·파이프 배치와 메시 합치기 (월드 좌표 기준, 루트는 원점에 둔다).</summary>
    static class ScenarioGeometry
    {
        public static Transform Group(Transform parent, string name, Vector3 pos = default, float yaw = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        /// <summary>최소·최대 좌표로 상자 생성.</summary>
        public static Transform BoxMinMax(Transform p, string name, Material m, Vector3 min, Vector3 max, bool collider = false)
            => Box(p, name, m, (min + max) * .5f, max - min, collider);

        public static Transform Box(Transform p, string name, Material m, Vector3 center, Vector3 size, bool collider = false, float rotZ = 0, float rotY = 0)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(p, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0, rotY, rotZ);
            go.transform.localScale = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go.transform;
        }

        public static Transform Cylinder(Transform p, string name, Material m, Vector3 a, Vector3 b, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = (a + b) * .5f;
            var dir = b - a;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            go.transform.localScale = new Vector3(radius * 2, dir.magnitude * .5f, radius * 2);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>표지판 판. facing = 표지판에서 보는 사람 쪽 방향.</summary>
        public static Transform Panel(Transform p, string name, Material m, Vector3 center, Vector2 size, Vector3 facing)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.LookRotation(-facing.normalized, Vector3.up);
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        public static Light PointLight(Transform p, string name, Vector3 pos, Color c, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>group 아래 MeshRenderer 들을 재질별로 하나의 메시로 합친다 (콜라이더는 유지할 것만 남김).</summary>
        public static void Combine(Transform group, string meshName)
        {
            var renderers = group.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.GetComponent<Collider>() == null).ToList();
            if (renderers.Count < 2) return;
            var byMat = renderers.GroupBy(r => r.sharedMaterial);
            int k = 0;
            var toKill = new List<GameObject>();
            foreach (var g in byMat)
            {
                var list = g.ToList();
                var ci = list.Select(r => new CombineInstance
                {
                    mesh = r.GetComponent<MeshFilter>().sharedMesh,
                    transform = group.worldToLocalMatrix * r.transform.localToWorldMatrix
                }).ToArray();
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(ci, true, true);
                mesh.RecalculateBounds();
                string path = ScenarioAssets.Out + "Meshes/" + meshName + "_" + k++ + ".asset";
                var prev = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (prev) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject(meshName + " (" + g.Key.name + ")");
                go.transform.SetParent(group, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = g.Key;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                toKill.AddRange(list.Select(r => r.gameObject));
            }
            foreach (var go in toKill) if (go) Object.DestroyImmediate(go);
        }
    }
}
