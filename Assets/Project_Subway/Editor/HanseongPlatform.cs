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
    const float F = .0058f, Center = 2.543f, WallX = 20.8f, ScreenX = 15.159f;
    static void Screen()
    {
        var t = Group(null, "PlatformScreenDoors");
        var f = Group(t, "Frame");
        B(f, "Top rail", "Rail", 0, 2.36f, 0, 7.28f, .14f, .188f, .008f);
        B(f, "Sill", "Steel", 0, .013f, 0, 7.28f, .025f, .21f, .002f);
        B(f, "Track", "Seal", 0, .026f, .01f, 7.28f, .004f, .03f);
        var h = Group(t, "HeaderPanel");
        B(h, "Lightbox", "Ivory", 0, 2.723f, 0, 7.28f, .588f, .27f, .009f, true);
        B(h, "Route line", "Orange", 0, 2.50f, -.138f, 7.28f, .043f, .007f);
        B(h, "Crown", "Steel", 0, 3.035f, 0, 7.28f, .047f, .32f, .004f);
        Label(h, "Station", 0, 2.727f, -.144f, 4.23f, .527f);
        foreach (float x in new[] { -.13f, 0, .13f })
            Front(h, "Door status", "Lens", x, 2.385f, -.104f, .032f, .023f);
        var fixedPane = Group(t, "FixedGlass");
        for (int s = -1; s <= 1; s += 2)
        {
            var door = Group(t, s < 0 ? "DoorLeft" : "DoorRight", s * .442f, 0, .044f);
            Frame(door, "Frame", "Steel", .881f, 2.261f, .038f, .058f, 0, 1.158f);
            B(door, "Safety glass", "Glass", 0, 1.167f, 0, .811f, 2.17f, .012f);
            B(door, "Kick plate", "Rail", 0, .101f, -.004f, .881f, .145f, .063f, .004f);
            B(door, "Seal", "Seal", -s * .425f, 1.16f, -.031f, .029f, 2.254f, .013f);
            var warn = Group(door, "WarningLabels");
            B(warn, "Decal backing", "Slate", 0, 1.39f, -.014f, .577f, .16f, .01f, .005f);
            Label(warn, "Warning", 0, 1.39f, -.021f, .568f, .143f);
            Label(Group(warn, "Interior", 0, 1.39f, .02f, 180), "Warning", 0, 0, 0, .568f, .143f);
            var handle = Group(door, "TracksideHandle", s * .234f, 1.01f, .069f);
            B(handle, "Grip", "Red", 0, 0, 0, .322f, .037f, .035f, .008f, true);
            foreach (float dx in new[] { -.132f, .132f })
                B(handle, "Base", "Slate", dx, 0, -.033f, .039f, .054f, .058f, .003f);
            Hit(door, .88f, 2.26f, .063f, 0, 1.159f);
            for (int k = 0; k < 2; k++)
            {
                float x = s * (1.582f + k * 1.368f);
                B(fixedPane, "Pane", "Glass", x, 1.16f, -.052f, 1.32f, 2.23f, .015f, 0, true);
                B(fixedPane, "Lower panel", "Rail", x, .298f, -.05f, 1.324f, .55f, .072f, .004f);
                B(fixedPane, "Brushed strip", "Steel", x, .559f, -.089f, 1.319f, .041f, .011f);
                B(fixedPane, "Foot trim", "Nickel", x, .078f, -.088f, 1.319f, .074f, .01f);
                B(fixedPane, "Visibility band", "Orange", x, 1.006f, -.064f, 1.32f, .034f, .004f);
                B(fixedPane, "Frost line", "LightGrey", x, 1.058f, -.064f, 1.32f, .014f, .004f);
            }
            foreach (float x in new[] { .909f, 2.266f, 3.612f })
                B(f, "Mullion", "Steel", s * x, 1.16f, -.059f, .061f, 2.28f, .093f, .005f);
        }
        Bake(t);
    }
    // One low-poly stud with a flat crown and a sloping lip. The tile hides its base.
    static Mesh Stud()
    {
        var v = new List<V> { P(0, .006f, 0) };
        var normals = new List<V> { V.up };
        var uv = new List<Vector2> { new Vector2(.5f, .5f) };
        var indices = new List<int>();
        for (int k = 0; k < 8; k++)
        {
            var axis = P(Sin(k * PI / 4), 0, Cos(k * PI / 4));
            v.Add(axis * .010f + V.up * .006f);
            v.Add(axis * .014f);
            normals.Add((axis * .48f + V.up).normalized);
            normals.Add((axis + V.up * .21f).normalized);
            uv.Add(new Vector2(.5f + axis.x * .35f, .5f + axis.z * .35f));
            uv.Add(new Vector2(.5f + axis.x * .50f, .5f + axis.z * .50f));
            int i = 1 + 2 * k, j = 1 + 2 * ((k + 1) % 8);
            indices.AddRange(new[] { 0, i, j });
            Quad(indices, i, i + 1, j + 1, j);
        }
        return Grid(v, normals, uv, indices);
    }
    static void Edge(T t)
    {
        var dots = Group(t, "Tactile strip");
        for (int i = 0; i < 80; i++)
        {
            float z = Center - 12 + .15f + i * .30f;
            B(dots, "Tile", "Yellow", 15.778f, .006f, z, .298f, .012f, .298f, .002f);
            for (int a = -2; a <= 2; a++)
                for (int b = -2; b <= 2; b++)
                {
                    V pos = P(15.778f + a * .057f, .012f, z + b * .057f);
                    Shape(dots, "Stud", Cache("Stud", Stud), "Yellow", pos);
                }
        }
        Join(dots);
        B(t, "Safety line", "Yellow", 15.531f, .003f, Center, .033f, .005f, 24);
        foreach (float z in stops)
            B(t, "Threshold", "Steel", 14.943f, -.032f, z, .148f, .064f, 1.684f, .003f, true);
        B(t, "Edge band", "Rail", 15.356f, .002f, Center, .103f, .004f, 24);
        foreach (float z in stops)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                var ar = Group(t, "Boarding line", 16.01f, .004f, z + j * 1.07f);
                B(ar, "Mark", "Ink", .29f, 0, 0, .55f, .005f, .052f);
                B(ar, "Mark", "Ink", .04f, 0, -j * .126f, .051f, .005f, .253f);
            }
        }
    }
    static void Wall(T t, float z0, float z1)
    {
        float z = (z0 + z1) / 2, len = z1 - z0;
        B(t, "Ceramic", "Tile", WallX + .10f, 1.8f, z, .2f, 3.6f, len, 0, true, 1.8f);
        B(t, "Baseboard", "Slate", WallX - .012f, .103f, z, .03f, .206f, len);
        B(t, "Dado", "Ink", WallX - .01f, .736f, z, .026f, .216f, len);
        B(t, "Orange trim", "Orange", WallX - .012f, .885f, z, .028f, .043f, len);
        B(t, "Aluminium trim", "Steel", WallX - .019f, 2.606f, z, .04f, .087f, len);
    }
    static void Hall(T p, T lights)
    {
        var t = Group(p, "Platform", 0, F, 0);
        B(t, "Granite tiles", "Paving", 17.911f, -.185f, Center, 5.818f, .37f, 24, 0, true, 2.4f);
        B(t, "Platform face", "Concrete", 15.31f, -.796f, Center, .615f, 1.17f, 24, 0, true, 1.9f);
        Wall(t, Center - 12, Center - 1.76f);
        Wall(t, Center + 1.76f, Center + 12);
        B(t, "Ceiling", "LightGrey", 18.11f, 3.508f, Center, 5.99f, .154f, 24, 0, true);
        B(t, "Above screens", "Slate", 15.15f, 3.247f, Center, .14f, .41f, 24);
        var lines = Group(t, "Ceiling slats");
        for (int i = 0; i < 34; i++)
            B(lines, "Joint", "Rail", 15.4f + i * .16f, 3.426f, Center, .009f, .016f, 24);
        for (int i = -4; i <= 4; i++)
            B(lines, "Crossrail", "Steel", 18.07f, 3.414f, Center + i * 2.95f, 5.74f, .031f, .047f);
        foreach (float x in new[] { 15.717f, 18.004f, 20.19f })
        {
            B(lines, "Housing", "Rail", x, 3.388f, Center, .194f, .082f, 24);
            for (int i = 0; i < 10; i++)
                B(lines, "Diffuser", "Lamp", x, 3.334f, Center - 10.8f + 2.4f * i, .132f, .031f, 2.355f, .008f);
        }
        Join(lines);
        foreach (int s in new[] { -1, 1 })
        {
            float z = Center + s * 12.02f;
            B(t, "End wall", "Tile", 17.92f, 1.75f, z, 5.94f, 3.5f, .125f, 0, true, 1.8f);
            var endSign = Group(t, "End panel", 17.934f, 1.822f, z - s * .089f, s > 0 ? 0 : 180);
            B(endSign, "Sign frame", "Steel", 0, 0, 0, 3.14f, .423f, .053f, .009f);
            Label(endSign, "Station", 0, 0, -.028f, 3.086f, .386f);
            B(t, "End band", "Ink", 17.92f, .741f, z - s * .071f, 5.94f, .218f, .024f);
            B(t, "Route band", "Orange", 17.92f, .885f, z - s * .071f, 5.94f, .045f, .024f);
            B(t, "End screen", "Slate", 15.158f, 1.56f, Center + s * 11.455f, .183f, 3.12f, 1.13f, .006f, true);
            var pier = Group(t, "Pier", 18.41f, 0, Center + s * 7.19f);
            B(pier, "Tiled pier", "Tile", 0, 1.692f, 0, .642f, 3.384f, .642f, 0, true, 1.28f);
            B(pier, "Foot", "Rail", 0, .14f, 0, .682f, .28f, .682f, .012f);
            B(pier, "Cap", "Steel", 0, 3.276f, 0, .692f, .222f, .692f, .012f);
            B(pier, "Line", "Orange", 0, 2.25f, 0, .657f, .082f, .657f);
            for (int k = 0; k < 4; k++)
                Label(Group(pier, "Station", 0, 0, 0, k * 90), "Column", 0, 1.66f, -.324f, .45f, .60f);
        }
        for (int i = -3; i <= 3; i++)
        {
            LightAt(lights, 16.74f, 2.94f, Center + i * 3.55f, 1.86f, 5.31f, "F3F9FF");
            LightAt(lights, 19.51f, 2.88f, Center + i * 3.55f, 1.55f, 4.84f);
        }
        Edge(t);
        Screen();
        foreach (float z in stops)
            Place("PlatformScreenDoors", t, ScreenX, 0, z, -90);
        Hydrant();
        Lamps();
        B(t, "Mounting frame", "Slate", 20.766f, 1.02f, 5.885f, .07f, 1.355f, .827f);
        Place("IndoorHydrant", t, 20.747f, 1.02f, 5.885f, 90);
        Place("EmergencyLightCabinet", t, 20.793f, 1.329f, 4.99f, 90);
        var sign = Group(t, "Equipment sign", 20.775f, 2.104f, 5.52f, 90);
        B(sign, "Back", "Ink", 0, 0, 0, 1.68f, .304f, .043f, .01f);
        Label(sign, "Facilities", 0, 0, -.023f, 1.656f, .281f);
    }
}




