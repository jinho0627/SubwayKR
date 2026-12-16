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
    static void Surface(string id, string hex, int across, int rows, float grit, float smooth, bool brush = false)
    {
        int n = 512;
        var baseMap = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var detail = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
        var pixels = new Color32[n * n];
        var normals = new Color32[n * n];
        var rand = new System.Random(318);
        var c = C(hex);
        float[] heights = new float[n * n];
        float[] lines = new float[n];
        for (int i = 0; i < n; i++)
            lines[i] = (float)rand.NextDouble() - .5f;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int a = j * n + i;
                float u = i / (float)n, v = j / (float)n;
                float edge = Min(across == 0 ? 100 : Abs(u * across - Round(u * across)) * n / across, rows == 0 ? 100 : Abs(v * rows - Round(v * rows)) * n / rows);
                float noise = (float)rand.NextDouble() - .5f;
                float patch = PerlinNoise(u * 8, v * 8) - .5f;
                float stone = (PerlinNoise(u * 80, v * 80) - .5f);
                float scale = 1 + (noise * .68f + stone * .55f + patch * .39f + (brush ? lines[j] * 1.6f : 0)) * grit;
                if (across > 0)
                {
                    scale += .027f * Sin(Floor(u * across) * 9 + Floor(v * rows) * 13);
                    scale *= Lerp(.60f, 1, Clamp01((edge - .4f) / 1.05f));
                }
                if (id == "Paving" && noise > .44f)
                    scale -= .1f;
                pixels[a] = new Color(c.r * scale, c.g * scale, c.b * scale, 1);
                heights[a] = Min(1, edge / 2f) * .35f + grit * (stone + noise) * .55f;
            }
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = heights[j * n + (i + n - 1) % n] - heights[j * n + (i + 1) % n];
                float y = heights[((j + n - 1) % n) * n + i] - heights[((j + 1) % n) * n + i];
                normals[j * n + i] = new Color(.5f + x * .5f, .5f + y * .5f, 1, 1);
            }
        baseMap.SetPixels32(pixels);
        baseMap.Apply();
        detail.SetPixels32(normals);
        detail.Apply();
        var m = Mat(id, "FFFFFF", brush ? .46f : 0, smooth, Asset(baseMap, "Textures/" + id + ".asset"));
        m.SetTexture("_BumpMap", Asset(detail, "Textures/" + id + "_N.asset"));
        m.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
    }
    static void Palette()
    {
        Surface("Paving", "A7A59F", 4, 4, .20f, .28f);
        Surface("Tile", "D8DBD8", 3, 6, .045f, .37f);
        Surface("Concrete", "626970", 2, 2, .26f, .13f);
        Surface("Steel", "BCC6CC", 0, 0, .068f, .55f, true);
        Surface("Red", "BA1E2A", 0, 0, .054f, .41f);
        Surface("Porcelain", "E6E1D1", 0, 0, .045f, .31f);
        Surface("Stair", "ABA69D", 0, 0, .21f, .23f);
        Mat("Nickel", "C8D1D4", .53f, .66f);
        Mat("Slate", "38434B", .32f, .35f);
        Mat("Seal", "1A2025", 0, .21f);
        Mat("Dark", "111920");
        Mat("Rail", "626E76", .52f, .38f);
        Mat("Ivory", "EAECE7");
        Mat("LightGrey", "B6BFC3");
        Mat("Ink", "173341");
        Mat("Black", "22272A");
        Mat("Cloth", "DACFAD", 0, .14f);
        Mat("Wine", "7A1322");
        Mat("Orange", "EB711F");
        Mat("Yellow", "EDB624", .03f, .3f);
        Mat("Gold", "BA8845", .4f, .45f);
        Mat("Lamp", "F4FDFF", 0, .43f, null, 1.32f);
        Mat("Signal", "FF2833", .1f, .6f, null, .6f);
        Mat("Lens", "BFCDDA", .19f, .72f, null, .21f);
        Mat("Frosted", "AEBDC2", 0, .18f);
        Mat("Green", "16876C");
        Mat("Glass", "1E3744", .12f, .71f, null, 0, .29f);
        Mat("Clear", "B2D1DB", .05f, .7f, null, 0, .064f);
        foreach (string path in Directory.GetFiles(D + "Textures", "*.png"))
        {
            string id = Path.GetFileNameWithoutExtension(path);
            if (id.StartsWith("Car_"))
                continue;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path.Replace('\\', '/'));
            if (!tex)
                throw new Exception(path);
            Mat("Sign_" + id, "FFFFFF", 0, .18f, tex, id == "Exit" || id == "Way" ? .48f : .12f);
        }
    }
    // Collapse decorative pieces of one fixed assembly, keeping interactive transforms independent.
    static void Join(T p)
    {
        var list = p.GetComponentsInChildren<MeshFilter>().ToArray();
        foreach (var group in list.GroupBy(m => m.GetComponent<MeshRenderer>().sharedMaterial))
        {
            var parts = group.Select(m => new CombineInstance { mesh = m.sharedMesh, transform = p.worldToLocalMatrix * m.transform.localToWorldMatrix }).ToArray();
            string id = p.name + "_" + group.Key.name;
            var result = Cache(id, () => { var m = new Mesh(); m.indexFormat = IndexFormat.UInt32; m.CombineMeshes(parts); return m; });
            Shape(p, group.Key.name, result, group.Key.name, V.zero);
        }
        foreach (var f in list)
            if (f)
                Object.DestroyImmediate(f.gameObject);
    }
}


