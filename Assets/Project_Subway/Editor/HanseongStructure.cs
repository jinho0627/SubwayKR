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
    static void Stairs(T station, T lights)
    {
        var t = Group(station, "Exit stair", WallX, F, Center, 90);
        // The local +Z axis goes up the stair. Travel direction aligns with the centre pair of doors.
        const float rise = .162f, run = .314f, start = .365f;
        const int count = 18;
        float topY = rise * count, end = start + count * run;
        var trim = Group(t, "Stair nosings");
        B(t, "Apron", "Paving", 0, -.106f, start / 2, 3.52f, .212f, start, 0, true, 2.4f);
        for (int i = 0; i < count; i++)
        {
            float z = start + i * run, y = (i + 1) * rise;
            B(t, "Step " + (i + 1), "Stair", 0, y / 2, z + run * .5f, 3.52f, y, run, .004f, true, .84f);
            B(trim, "Edge strip", "Rail", 0, y + .001f, z + .039f, 3.505f, .005f, .068f);
            B(trim, "Groove", "Seal", 0, y + .005f, z + .02f, 3.5f, .004f, .009f);
            if (i == 0 || i == count - 1)
                B(trim, "Contrast", "Yellow", 0, y - .029f, z - .002f, 3.51f, .045f, .006f);
        }
        Join(trim);
        B(t, "Upper landing", "Paving", 0, topY - .18f, end + 1.354f, 3.52f, .36f, 2.71f, 0, true, 2.4f);
        B(t, "Exit lobby", "Tile", 0, topY + 1.58f, end + 2.71f, 3.66f, 3.25f, .14f, 0, true, 1.8f);
        B(t, "Upper ceiling", "Ivory", 0, topY + 3.18f, 4.522f, 3.74f, .136f, 8.91f);
        B(t, "Lintel", "Tile", 0, 4.3f, .096f, 3.543f, 3.11f, .181f, 0, true, 1.8f);
        B(t, "Exit frame", "Steel", 0, topY + 1.163f, end + 2.595f, 2.212f, 2.328f, .124f, .013f);
        for (int s = -1; s <= 1; s += 2)
        {
            var exit = Group(t, s < 0 ? "ExitLeft" : "ExitRight", s * .52f, topY + 1.13f, end + 2.52f);
            B(exit, "Frosted exit panel", "Frosted", 0, 0, 0, 1.01f, 2.218f, .034f, .004f, true);
            B(exit, "Kick plate", "Steel", 0, -.98f, -.021f, .991f, .229f, .014f, .004f);
            B(exit, "Band", "Green", 0, .278f, -.021f, 1.005f, .042f, .007f);
            B(exit, "Top trim", "Steel", 0, 1.055f, -.021f, 1.005f, .094f, .011f);
            B(exit, "Hinge", "Rail", s * .48f, .652f, -.021f, .021f, .174f, .021f, .005f);
            B(exit, "Push rail", "Steel", 0, -.1f, -.043f, .892f, .066f, .064f, .006f, true);
            B(t, "Exit skirting", "Rail", s * 1.736f, topY + .093f, end + 1.31f, .04f, .186f, 2.62f);
            B(t, "Stair wall", "Tile", s * 1.848f, 3.121f, 4.427f, .176f, 6.3f, 8.55f, 0, true, 1.8f);
            B(t, "Trimmer", "Steel", s * 1.74f, 1.382f, .018f, .062f, 2.764f, .15f, .007f);
            float x = 1.53f * s;
            var rail = Group(t, "Handrail " + s);
            for (int i = 0; i <= 18; i += 3)
            {
                float z = start + i * run;
                Pipe(rail, "Post", "Nickel", P(x, rise * i - .02f, z + .012f), P(x, rise * i + .997f, z + .012f), .025f);
                Pipe(rail, "Shoe", "Steel", P(x, rise * i, z - .038f), P(x, rise * i + .036f, z - .038f), .054f);
            }
            for (float y = .55f; y < 1.05f; y += .444f)
            {
                Tube(rail, "Sloped rail", "Nickel", .031f, P(x, y, .057f), P(x, y, start), P(x, topY + y, end), P(x, topY + y, end + .62f));
            }
            Pipe(rail, "Return", "Nickel", P(x, topY, end + .62f), P(x, topY + .994f, end + .62f), .025f);
            Pipe(rail, "Return", "Nickel", P(x, 0, .057f), P(x, .994f, .057f), .025f);
            Join(rail);
            var strip = B(t, "Wall band", "Ink", s * 1.747f, topY / 2 + 1.22f, start + count * run / 2, .026f, .231f, Sqrt(topY * topY + count * count * run * run));
            strip.localRotation = Quaternion.Euler(-Atan(rise / run) * Rad2Deg, 0, 0);
            B(t, "Upper wall band", "Ink", s * 1.747f, topY + 1.22f, end + 1.317f, .026f, .206f, 2.634f);
        }
        B(t, "Concourse exit", "Green", 0, topY + 2.622f, end + 2.51f, 1.324f, .316f, .12f, .014f);
        Label(t, "Exit", 0, topY + 2.622f, end + 2.443f, 1.29f, .284f);
        B(t, "Overhead sign", "Ink", 0, 2.939f, -.075f, 2.105f, .472f, .144f, .014f);
        Label(t, "Way", 0, 2.939f, -.149f, 2.03f, .442f);
        for (int j = 0; j < 4; j++)
        {
            float z = 1.55f + 2.03f * j;
            B(t, "Stair light", "Lamp", 0, topY + 3.067f, z, 2.77f, .079f, .227f, .016f);
            LightAt(lights, WallX + z, 3.008f + Min(z * .47f, 2.49f), Center, j == 3 ? .76f : 1.55f, 5.53f);
        }
    }
    static void Tunnel(T station)
    {
        var t = Group(station, "Tunnel and track", 13.265f, F, Center);
        B(t, "Track bed", "Concrete", 0, -1.404f, 0, 6.62f, .29f, 66, 0, true, 2.45f);
        B(t, "Opposite wall", "Concrete", -3.17f, .322f, 0, .22f, 3.46f, 42, 0, true, 2.55f);
        var ties = Group(t, "Sleepers");
        for (int i = -48; i <= 48; i++)
            B(ties, "Concrete tie", "Rail", 0, -1.162f, i * .68f, 2.48f, .19f, .217f, .018f);
        Join(ties);
        for (int s = -1; s <= 1; s += 2)
        {
            B(t, "Rail foot", "Rail", s * .72f, -1.06f, 0, .147f, .031f, 66);
            B(t, "Web", "Slate", s * .72f, -.978f, 0, .05f, .152f, 66);
            B(t, "Running rail", "Steel", s * .72f, -.902f, 0, .081f, .048f, 66, .007f);
            B(t, "Tunnel end", "Dark", 0, 1.62f, s * 32.82f, 6.55f, 6.61f, .244f);
            B(t, "Far soffit", "Seal", 0, 4.18f, s * 26.65f, 6.5f, .25f, 12.5f);
            foreach (float x in new[] { -3.09f, 3.09f })
                B(t, "Far return", "Seal", x, 1.4f, s * 26.65f, .23f, 5.46f, 12.5f);
            for (int q = 0; q < 4; q++)
            {
                float z = s * (20.679f + 3 * q);
                B(t, "Portal header", "Slate", 0, 3.866f, z, 6.31f, .55f, .37f);
                foreach (float x in new[] { -2.867f, 2.867f })
                {
                    B(t, "Portal jamb", "Slate", x, 1.098f, z, .392f, 5.1f, .42f);
                    B(t, "Marker", "Lamp", x * .927f, 1.05f, z, .023f, .061f, .338f);
                }
            }
            B(t, "Return", "Concrete", 3.08f, 1.065f, s * 16.524f, .242f, 4.653f, 9.025f, 0, true, 2.53f);
        }
        for (int j = -5; j <= 5; j++)
        {
            B(t, "Conduit hanger", "Rail", -2.957f, .835f, j * 3.8f, .162f, .76f, .055f);
            if (j % 2 == 0)
                continue;
            B(t, "Maintenance light", "Rail", -2.951f, 1.678f, j * 3.8f, .151f, .174f, .769f, .019f);
            B(t, "Maintenance diffuser", "Lamp", -2.868f, 1.678f, j * 3.8f, .029f, .105f, .666f, .007f);
            LightAt(t, -2.576f, 1.634f, j * 3.8f, 1.15f, 3.1f, "DCF0FF");
        }
        for (int i = 0; i < 4; i++)
            Pipe(t, "Cable conduit", "Slate", P(-2.98f, .63f + i * .139f, -20), P(-2.98f, .63f + i * .139f, 20), .042f);
        var shell = Group(t, "Vault segments");
        for (int i = 6; i < 32; i++)
        {
            float a = (i + .5f) * PI / 32;
            B(shell, "Lining", "Concrete", 3.125f * Cos(a), 2.039f + 3.125f * Sin(a), 0, .17f, .323f, 42, 0, false, 1.89f).localRotation = Quaternion.Euler(0, 0, a * Rad2Deg);
        }
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 6; i++)
            {
                float a = (i + .5f) * PI / 32;
                B(shell, "Lining", "Concrete", 3.125f * Cos(a), 2.039f + 3.125f * Sin(a), s * 16.52f, .17f, .323f, 9.04f, 0, false, 1.89f).localRotation = Quaternion.Euler(0, 0, a * Rad2Deg);
            }
        Join(shell);
        B(t, "Vault return", "Concrete", 2.18f, 4.001f, 0, .13f, 1.186f, 24, 0, false, 1.72f);
        var ribs = Group(t, "Arch ribs");
        for (int j = -5; j <= 5; j++)
            for (int i = Abs(j) >= 4 ? 0 : 6; i < 32; i++)
            {
                float a = (i + .5f) * PI / 32;
                B(ribs, "Rib", "Rail", 3.028f * Cos(a), 2.039f + 3.028f * Sin(a), j * 3.8f, .109f, .309f, .167f).localRotation = Quaternion.Euler(0, 0, a * Rad2Deg);
            }
        Join(ribs);
    }
}




