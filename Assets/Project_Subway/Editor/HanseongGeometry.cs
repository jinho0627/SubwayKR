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
