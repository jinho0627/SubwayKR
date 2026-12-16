// 교육용 씬 제작 보조: 간단한 저폴리 메시·재질을 코드로 만든다. (에디터 전용, 게임 실행에는 포함되지 않음)
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SubwayEdu.EditorTools
{
    public static class EduMeshKit
    {
        public const string Root = "Assets/Project_Subway/Education/";
        public const string MatDir = Root + "Materials/";
        public const string GenDir = Root + "Generated/";

        // ---------- 재질 ----------
        public static Material Lit(string name, Color color, float smooth = .4f, float metal = 0f, Color? emission = null, Texture tex = null)
        {
            System.IO.Directory.CreateDirectory(MatDir);
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetTexture("_BaseMap", tex);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            SetOpaque(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Transparent(string name, Color color, float smooth = .9f, bool unlit = false)
        {
            var m = unlit ? Unlit(name, color) : Lit(name, color, smooth);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Unlit(string name, Color color)
        {
            System.IO.Directory.CreateDirectory(MatDir);
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_BaseColor", color);
            SetOpaque(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void SetOpaque(Material m)
        {
            m.SetFloat("_Surface", 0);
            m.SetFloat("_ZWrite", 1);
            m.SetFloat("_SrcBlend", 1);
            m.SetFloat("_DstBlend", 0);
            m.SetOverrideTag("RenderType", "Opaque");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = -1;
        }

        public static void DoubleSided(Material m) { m.SetFloat("_Cull", 0); EditorUtility.SetDirty(m); }

        // 은박 주름 느낌의 회색 노이즈 텍스처 (단순)
        public static Texture2D CrinkleTexture(string name)
        {
            System.IO.Directory.CreateDirectory(GenDir);
            string path = GenDir + name + ".png";
            if (!System.IO.File.Exists(path))
            {
                const int N = 128;
                var t = new Texture2D(N, N, TextureFormat.RGB24, false);
                var rnd = new System.Random(7);
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = x / (float)N, v = y / (float)N;
                        float n = Mathf.PerlinNoise(u * 9, v * 9) * .6f + Mathf.PerlinNoise(u * 31 + 3, v * 23) * .3f + (float)rnd.NextDouble() * .1f;
                        float ridge = 1 - Mathf.Abs(Mathf.Sin((u * 5 + n * 2.2f) * Mathf.PI));
                        float g = Mathf.Lerp(.72f, 1f, n * .7f + ridge * .3f);
                        px[y * N + x] = new Color(g, g, g * 1.01f);
                    }
                t.SetPixels(px);
                t.Apply();
                System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- 메시 저장 ----------
        public static Mesh Save(Mesh m, string name)
        {
            System.IO.Directory.CreateDirectory(GenDir);
            string path = GenDir + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            m.name = name;
            m.RecalculateBounds();
            if (old)
            {
                // 같은 경로를 덮어써서 기존 참조(GUID)를 유지
                old.Clear();
                old.indexFormat = m.indexFormat;
                old.SetVertices(m.vertices); old.SetNormals(m.normals); old.SetUVs(0, m.uv);
                old.subMeshCount = m.subMeshCount;
                for (int s = 0; s < m.subMeshCount; s++) old.SetTriangles(m.GetTriangles(s), s);
                old.RecalculateBounds(); old.RecalculateTangents();
                EditorUtility.SetDirty(old);
                Object.DestroyImmediate(m);
                return old;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------- 기본 도형 ----------
        /// <summary>타원체 일부. lat0/lat1: 위(0)에서 아래(180) 각도, lon0/lon1: +Z 기준 Y축 둘레 각도.</summary>
        public static Mesh Ellipsoid(Vector3 center, Vector3 radii, float lat0, float lat1, float lon0, float lon1, int rings, int segs, float uvScale = 1)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float lat = Mathf.Lerp(lat0, lat1, i / (float)rings) * Mathf.Deg2Rad;
                for (int j = 0; j <= segs; j++)
                {
                    float lon = Mathf.Lerp(lon0, lon1, j / (float)segs) * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Sin(lat) * Mathf.Sin(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Cos(lon));
                    v.Add(center + Vector3.Scale(d, radii));
                    n.Add(new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized);
                    uv.Add(new Vector2(j / (float)segs, i / (float)rings) * uvScale);
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = i * (segs + 1) + j, b = a + segs + 1;
                    tri.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            return m;
        }

        /// <summary>축(axis) 방향 원기둥 (양 끝 막음).</summary>
        public static Mesh Cylinder(Vector3 a, Vector3 b, float r, int segs = 16, bool caps = true, float r2 = -1)
        {
            if (r2 < 0) r2 = r;
            var axis = (b - a).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized;
            var w = Vector3.Cross(axis, u);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= segs; j++)
            {
                float t = j / (float)segs * Mathf.PI * 2;
                var d = u * Mathf.Cos(t) + w * Mathf.Sin(t);
                v.Add(a + d * r); n.Add(d); uv.Add(new Vector2(j / (float)segs, 0));
                v.Add(b + d * r2); n.Add(d); uv.Add(new Vector2(j / (float)segs, 1));
            }
            for (int j = 0; j < segs; j++) { int k = j * 2; tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            if (caps)
            {
                foreach (var (c, rr, dir) in new[] { (a, r, -axis), (b, r2, axis) })
                {
                    int ci = v.Count; v.Add(c); n.Add(dir); uv.Add(new Vector2(.5f, .5f));
                    for (int j = 0; j <= segs; j++)
                    {
                        float t = j / (float)segs * Mathf.PI * 2;
                        var d = u * Mathf.Cos(t) + w * Mathf.Sin(t);
                        v.Add(c + d * rr); n.Add(dir); uv.Add(new Vector2(.5f + Mathf.Cos(t) * .5f, .5f + Mathf.Sin(t) * .5f));
                    }
                    for (int j = 0; j < segs; j++)
                    {
                        if (dir == axis) tri.AddRange(new[] { ci, ci + 1 + j, ci + 2 + j });
                        else tri.AddRange(new[] { ci, ci + 2 + j, ci + 1 + j });
                    }
                }
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            return m;
        }

        /// <summary>Y축 둘레 고리 (타원 가능). lon0~lon1 일부만 만들 수 있다.</summary>
        public static Mesh Torus(Vector3 center, float rx, float rz, float minor, float lon0 = 0, float lon1 = 360, int segs = 32, int sides = 8)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= segs; j++)
            {
                float lon = Mathf.Lerp(lon0, lon1, j / (float)segs) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(lon), 0, Mathf.Cos(lon));
                var c = center + new Vector3(dir.x * rx, 0, dir.z * rz);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * Mathf.PI * 2;
                    var d = dir * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                    v.Add(c + d * minor); n.Add(d); uv.Add(new Vector2(j / (float)segs, k / (float)sides));
                }
            }
            for (int j = 0; j < segs; j++)
                for (int k = 0; k < sides; k++)
                {
                    int a = j * (sides + 1) + k, b = a + sides + 1;
                    tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            return m;
        }

        public static Mesh Box(Vector3 center, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var src = g.GetComponent<MeshFilter>().sharedMesh;
            var v = src.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = center + Vector3.Scale(v[i], size);
            var m = new Mesh();
            m.vertices = v; m.normals = src.normals; m.uv = src.uv; m.triangles = src.triangles;
            Object.DestroyImmediate(g);
            return m;
        }

        /// <summary>가운데가 뚫린 사각 테두리 (마스크 착용 시 시야 가장자리).</summary>
        public static Mesh Frame(Vector2 inner, Vector2 outer, float z, float bulge)
        {
            // 4개 사다리꼴: 바깥쪽은 약간 뒤로 휘게 (bulge)
            var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
            Vector3 I(float x, float y) => new Vector3(x * inner.x, y * inner.y, z);
            Vector3 O(float x, float y) => new Vector3(x * outer.x, y * outer.y, z - bulge);
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ua, float ub)
            {
                int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(new Vector2(0, ua)); uv.Add(new Vector2(1, ua)); uv.Add(new Vector2(1, ub)); uv.Add(new Vector2(0, ub));
                tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            Quad(I(-1, 1), I(1, 1), O(1, 1), O(-1, 1), 0, 1);
            Quad(I(1, -1), I(-1, -1), O(-1, -1), O(1, -1), 0, 1);
            Quad(I(1, 1), I(1, -1), O(1, -1), O(1, 1), 0, 1);
            Quad(I(-1, -1), I(-1, 1), O(-1, 1), O(-1, -1), 0, 1);
            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            return m;
        }

        public static GameObject Part(Transform parent, string name, Mesh mesh, Material mat)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent, false);
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
    }
}
