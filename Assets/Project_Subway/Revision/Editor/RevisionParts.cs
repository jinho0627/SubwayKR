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
public static partial class CarriageRevision
{
    const string Base = "Assets/Project_Subway/", D = Base + "Revision/", SceneFile = Base + "Scenes/Subway_Environment_Revision.unity", Source = Base + "Scenes/Subway_Environment.unity", Out = "Revision_Preview/";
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
    static Camera cam;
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
    static Mesh Cache(string id, Func<Mesh> make)
    {
        if (meshes.TryGetValue(id, out var m))
            return m;
        var mesh = make();
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return meshes[id] = Asset(mesh, "Meshes/" + id + ".asset");
    }
    static T Shape(T p, string n, Mesh mesh, string mat, V at)
    {
        var t = Group(p, n, at.x, at.y, at.z);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mats[mat];
        r.shadowCastingMode = ShadowCastingMode.Off;
        return t;
    }
    static void Hit(T t, float x, float y, float z, float dx = 0, float dy = 0, float dz = 0)
    {
        var b = t.gameObject.AddComponent<BoxCollider>();
        b.size = P(x, y, z);
        b.center = P(dx, dy, dz);
    }
    static Mesh Grid(List<V> v, List<V> norms, List<Vector2> uv, List<int> ids)
    {
        var m = new Mesh();
        m.SetVertices(v);
        m.SetNormals(norms);
        m.SetUVs(0, uv);
        m.SetTriangles(ids, 0);
        return m;
    }
    static void Quad(List<int> tr, int a, int b, int c, int d)
    {
        tr.AddRange(new[] { a, b, c, a, c, d });
    }
    // Each face has its own UV island. Shared bevel normals keep the edges soft.
    static Mesh Panel(float w, float h, float d, float r, float tile)
    {
        V half = P(w, h, d) * .5f;
        r = Min(r, Min(half.x, Min(half.y, half.z)) * .96f);
        var v = new List<V>();
        var normals = new List<V>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        int k = r > 0 ? 4 : 2;
        for (int axis = 0; axis < 3; axis++)
            foreach (int sign in new[] { 1, -1 })
            {
                int u = (axis + 1) % 3, b = (axis + 2) % 3;
                if (axis == 0)
                {
                    u = 2;
                    b = 1;
                }
                if (axis == 1)
                {
                    u = 0;
                    b = 2;
                }
                int orient = (axis == 2 ? 1 : -1) * sign;
                int start = v.Count;
                for (int j = 0; j < k; j++)
                    for (int i = 0; i < k; i++)
                    {
                        V pt = V.zero;
                        pt[axis] = half[axis] * sign;
                        pt[u] = (i < k / 2 ? -1 : 1) * (half[u] - (i == 0 || i == k - 1 ? 0 : r));
                        pt[b] = (j < k / 2 ? -1 : 1) * (half[b] - (j == 0 || j == k - 1 ? 0 : r));
                        V core = V.zero;
                        for (int a = 0; a < 3; a++)
                            core[a] = Clamp(pt[a], -half[a] + r, half[a] - r);
                        V normal = (pt - core).normalized;
                        if (r == 0)
                            normal[axis] = sign;
                        v.Add(core + normal * r);
                        normals.Add(normal);
                        uvs.Add(new Vector2((pt[u] + half[u]) / (tile > 0 ? tile : 2 * half[u]), (pt[b] + half[b]) / (tile > 0 ? tile : 2 * half[b])));
                        if (i * j > 0)
                        {
                            int q = start + j * k + i;
                            if (orient > 0)
                                Quad(tris, q - k - 1, q - k, q, q - 1);
                            else
                                Quad(tris, q - k - 1, q - 1, q, q - k);
                        }
                    }
            }
        return Grid(v, normals, uvs, tris);
    }
    static string Key(params float[] ns) => string.Join("_", ns.Select(n => RoundToInt(n * 10000)));
    static T B(T p, string n, string mat, float x, float y, float z, float w, float h, float d, float r = 0, bool hit = false, float tile = 0)
    {
        bool custom = r > 0 || tile > 0;
        var m = custom ? Cache("Panel" + Key(w, h, d, r, tile), () => Panel(w, h, d, r, tile)) : Cache("Unit", () => Panel(1, 1, 1, 0, 0));
        var t = Shape(p, n, m, mat, P(x, y, z));
        if (!custom)
            t.localScale = P(w, h, d);
        if (hit)
        {
            if (custom)
                Hit(t, w, h, d);
            else
                Hit(t, 1, 1, 1);
        }
        return t;
    }
    static Mesh Turn(float[] points, int sides)
    {
        var v = new List<V>();
        var normals = new List<V>();
        var uv = new List<Vector2>();
        var tr = new List<int>();
        for (int j = 0; j < points.Length - 2; j += 2)
        {
            float r1 = points[j], y1 = points[j + 1], r2 = points[j + 2], y2 = points[j + 3];
            for (int i = 0; i <= sides; i++)
            {
                float t = i * 2 * PI / sides;
                V radial = P(Sin(t), 0, Cos(t));
                int a = v.Count;
                V norm = (radial * (y2 - y1) - V.up * (r2 - r1)).normalized;
                v.Add(radial * r1 + V.up * y1);
                v.Add(radial * r2 + V.up * y2);
                normals.Add(norm);
                normals.Add(norm);
                uv.Add(new Vector2((float)i / sides, y1));
                uv.Add(new Vector2((float)i / sides, y2));
                if (i > 0)
                    Quad(tr, a - 2, a, a + 1, a - 1);
            }
        }
        return Grid(v, normals, uv, tr);
    }
    static T Profile(T p, string name, string mat, V pos, params float[] points) => Shape(p, name, Cache(name + "_" + Key(points), () => Turn(points, 32)), mat, pos);
    static T Pipe(T p, string n, string mat, V a, V b, float radius, int sides = 16)
    {
        T t = Shape(p, n, Cache("Round" + sides, () => Turn(new[] { 0f, -.5f, 1, -.5f, 1, .5f, 0, .5f }, sides)), mat, (a + b) * .5f);
        t.localRotation = Quaternion.FromToRotation(V.up, b - a);
        t.localScale = P(radius, (b - a).magnitude, radius);
        return t;
    }
    static T Front(T p, string n, string mat, float x, float y, float z, float r, float d) => Pipe(p, n, mat, P(x, y, z + d / 2), P(x, y, z - d / 2), r, 32);
    static T Tube(T p, string n, string mat, float rad, params V[] path)
    {
        var t = Group(p, n);
        for (int i = 0; i < path.Length - 1; i++)
        {
            V v = (path[i + 1] - path[i]).normalized * rad * .21f;
            Pipe(t, "Segment", mat, path[i] - v, path[i + 1] + v, rad, 12);
        }
        return t;
    }
    static void Ring(T p, string n, string mat, V at, float radius, float gauge)
    {
        V[] pts = Enumerable.Range(0, 33).Select(i => at + P(Cos(i * PI / 16), Sin(i * PI / 16), 0) * radius).ToArray();
        Tube(p, n, mat, gauge, pts);
    }
    static void Label(T p, string n, float x, float y, float z, float w, float h, string label = null)
    {
        var t = Shape(p, label ?? n + " Label", Cache("Print", () => Grid(new List<V> { P(-.5f, -.5f, 0), P(-.5f, .5f, 0), P(.5f, .5f, 0), P(.5f, -.5f, 0) }, new List<V> { V.back, V.back, V.back, V.back }, new List<Vector2> { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, new List<int> { 0, 1, 2, 0, 2, 3 })), "Sign_" + n, P(x, y, z));
        t.localScale = P(w, h, 1);
    }
    static void Frame(T p, string name, string mat, float w, float h, float thick, float depth, float z, float y = 0)
    {
        T f = Group(p, name, 0, y, z);
        for (int s = -1; s <= 1; s += 2)
        {
            B(f, "Stile", mat, s * (w - thick) * .5f, 0, 0, thick, h, depth, .002f);
            B(f, "Rail", mat, 0, s * (h - thick) * .5f, 0, w - 2 * thick, thick, depth, .002f);
        }
    }
    static void Bake(T t)
    {
        string path = D + "Prefabs/" + t.name + ".prefab";
        var pf = PrefabUtility.SaveAsPrefabAsset(t.gameObject, path);
        if (!pf)
            throw new Exception(path);
        prefabs[t.name] = pf;
        Object.DestroyImmediate(t.gameObject);
    }
    static T Place(string id, T p, float x, float y, float z, float yaw = 0, string n = null)
    {
        var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefabs[id], p)).transform;
        t.localPosition = P(x, y, z);
        t.localRotation = Quaternion.Euler(0, yaw, 0);
        if (n != null)
            t.name = n;
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
        return t;
    }
}

