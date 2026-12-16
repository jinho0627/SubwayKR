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
    static void Lower()
    {
        var root = Group(null, "SeatCock");
        var pocket = Group(root, "RecessInterior");
        Frame(pocket, "Box liner", "Rail", .35f, .224f, .009f, .158f, .079f);
        B(pocket, "Back", "Dark", 0, 0, .16f, .35f, .224f, .009f, .002f, true);
        Frame(root, "MountFlange", "Rail", .394f, .262f, .021f, .076f, .037f);
        Frame(root, "Frame", "Steel", .401f, .265f, .027f, .016f, -.006f);
        Frame(root, "Rubber seal", "Seal", .352f, .22f, .008f, .008f, -.016f);
        for (int i = -1; i <= 1; i += 2)
        {
            for (int j = -1; j <= 1; j += 2)
            {
                Front(root, "Flush screw", "Nickel", i * .185f, j * .115f, -.015f, .0055f, .0035f);
                B(root, "Slot", "Slate", i * .185f, j * .115f, -.017f, .006f, .0014f, .001f);
            }
            Pipe(root, i < 0 ? "PipeLeft" : "PipeRight", "Rail", P(i * .172f, -.026f, .102f), P(i * .029f, -.026f, .102f), .021f, 24);
            Pipe(root, "Coupling", "Nickel", P(i * .065f, -.026f, .102f), P(i * .043f, -.026f, .102f), .026f, 12);
            Pipe(root, "Ferrule", "Gold", P(i * .046f, -.026f, .102f), P(i * .027f, -.026f, .102f), .027f, 8);
            Pipe(root, "Pipe clamp", "Slate", P(i * .148f, -.026f, .102f), P(i * .143f, -.026f, .102f), .024f);
            B(root, "Hinge plate", "Nickel", i * .118f, .119f, -.018f, .061f, .025f, .006f, .002f);
            Pipe(root, "Hinge", "Steel", P(i * .118f - .033f, .104f, -.028f), P(i * .118f + .033f, .104f, -.028f), .007f);
        }
        Pipe(root, "ValveBody", "Copper", P(-.037f, -.026f, .102f), P(.037f, -.026f, .102f), .035f, 24);
        Pipe(root, "Neck", "Copper", P(0, -.023f, .102f), P(0, .027f, .102f), .022f);
        Front(root, "Spindle", "Gold", 0, .022f, .083f, .014f, .046f);
        var lever = Group(root, "LeverPivot", 0, .022f, .059f);
        var grip = Group(lever, "CockHandle");
        B(grip, "Hub", "Copper", -.023f, 0, 0, .065f, .016f, .012f, .003f);
        B(grip, "Offset", "Red", -.064f, .006f, 0, .029f, .014f, .011f, .002f).localRotation = Quaternion.Euler(0, 0, -25);
        B(grip, "Red grip", "Red", -.104f, .012f, 0, .068f, .017f, .014f, .004f);
        Hit(grip, .144f, .033f, .024f, -.066f, .006f);
        Group(grip, "GripAnchor", -.104f, .012f, 0);
        Front(lever, "End nut", "Steel", 0, 0, -.008f, .009f, .009f);
        var pivot = Group(root, "HingePivot", 0, .104f, -.028f);
        var cover = Group(pivot, "Cover", 0, -.106f, 0);
        B(cover, "Enamel", "Red", 0, 0, 0, .345f, .205f, .014f, .006f, true);
        Label(cover, "CockCard", 0, .011f, -.008f, .291f, .134f, "InstructionLabel");
        Front(cover, "Latch base", "Slate", 0, -.077f, -.009f, .015f, .006f);
        Front(cover, "Latch", "Nickel", 0, -.077f, -.022f, .011f, .022f);
        Front(cover, "Knob", "Steel", 0, -.077f, -.032f, .015f, .008f);
        Group(cover, "GripAnchor", 0, -.077f, -.037f);
        Bake(root);
        var arrow = Group(null, "ArrowPlate");
        B(arrow, "Backing", "Red", 0, 0, 0, .246f, .126f, .006f, .003f);
        Label(arrow, "Left", 0, 0, -.0035f, .242f, .122f, "DirectionArrow");
        Bake(arrow);
    }
    static void Upper()
    {
        var root = Group(null, "EmergencyDial");
        B(root, "MountPanel", "LightGrey", 0, .19f, .004f, .235f, .739f, .02f, .008f, true);
        B(root, "Sign mount", "Ivory", 0, .36f, -.021f, .227f, .394f, .039f, .008f);
        B(root, "Border", "Wine", 0, .359f, -.041f, .19f, .377f, .005f, .002f);
        Label(root, "Legend", 0, .394f, -.044f, .184f, .3f, "InstructionPlate");
        Label(root, "Down", 0, .207f, -.044f, .184f, .075f, "DirectionArrow");
        var shell = Group(root, "Housing");
        B(shell, "Back plate", "Ivory", 0, 0, -.017f, .233f, .328f, .026f, .006f);
        Frame(shell, "Side walls", "Ivory", .235f, .33f, .013f, .064f, -.055f);
        B(shell, "Well", "Wine", 0, 0, -.033f, .206f, .209f, .008f);
        Label(shell, "States", 0, 0, -.038f, .193f, .193f, "StateMarkings");
        // Square housing with a circular throat, leaving the central opening clear.
        var v = new List<V>();
        var ns = new List<V>();
        var uv = new List<Vector2>();
        var tri = new List<int>();
        for (int i = 0; i <= 64; i++)
        {
            float a = i * PI / 32;
            var dir = P(Cos(a), Sin(a), 0);
            V inside = dir * .092f;
            V edge = dir / Max(Abs(dir.x) / .1175f, Abs(dir.y) / .163f);
            for (int j = 0; j < 4; j++)
            {
                V q = (j == 0 ? edge : inside) + V.forward * (j == 3 ? -.037f : -.089f);
                v.Add(q);
                ns.Add(j < 2 ? V.back : -dir);
                uv.Add(new Vector2(q.x + .5f, q.y + .5f));
            }
            int n = i * 4;
            if (i > 0)
            {
                Quad(tri, n - 4, n - 3, n + 1, n);
                Quad(tri, n - 2, n - 1, n + 3, n + 2);
            }
        }
        var bezel = Shape(shell, "CircularBezel", Cache("CircularHousing", () => Grid(v, ns, uv, tri)), "Ivory", V.zero);
        Ring(shell, "Steel lip", "Nickel", P(0, 0, -.09f), .093f, .0025f);
        Front(shell, "Spindle", "Rail", 0, 0, -.055f, .023f, .037f);
        var pivot = Group(root, "HandlePivot", 0, 0, -.065f);
        var handle = Group(pivot, "RotaryHandle");
        B(handle, "Handle", "Red", 0, 0, 0, .166f, .028f, .028f, .006f, true);
        Front(handle, "Boss", "Red", 0, 0, -.003f, .036f, .036f);
        Front(handle, "Metal collar", "Nickel", 0, 0, -.021f, .025f, .004f);
        Front(handle, "Central recess", "Seal", 0, 0, -.024f, .02f, .004f);
        B(handle, "Square drive", "Steel", 0, 0, -.026f, .018f, .018f, .005f, .001f);
        foreach (float s in new[] { -1f, 1f })
        {
            B(handle, "Inlay", "Ivory", s * .057f, 0, -.015f, .045f, .011f, .003f, .001f);
            Group(handle, s > 0 ? "GripAnchor" : "GripAnchorLeft", s * .067f, 0, -.016f);
            Pipe(root, "Pivot barrel", "Steel", P(s * .074f - .018f, .163f, -.105f), P(s * .074f + .018f, .163f, -.105f), .006f);
        }
        var hinge = Group(root, "CoverPivot", 0, .163f, -.107f);
        var cover = Group(hinge, "Cover", 0, -.164f, 0);
        B(cover, "Front", "Ivory", 0, .029f, 0, .233f, .266f, .017f, .004f, true);
        B(cover, "Bottom", "Ivory", 0, -.151f, 0, .233f, .025f, .017f, .004f);
        foreach (float s in new[] { -1f, 1f })
            B(cover, "Cheek", "Ivory", s * .076f, -.121f, 0, .081f, .037f, .017f);
        B(cover, "Finger recess", "Rail", 0, -.121f, .009f, .079f, .038f, .003f);
        B(cover, "LiftGrip", "Ivory", 0, -.136f, -.005f, .08f, .008f, .013f, .002f, true);
        Group(cover, "GripAnchor", 0, -.129f, -.011f);
        Label(cover, "Dial", 0, .021f, -.009f, .164f, .164f, "CoverMark");
        Bake(root);
    }
}

