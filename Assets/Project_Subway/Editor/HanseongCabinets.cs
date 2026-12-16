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
    static void Lamps()
    {
        var l = Group(null, "PortableLamp");
        Profile(l, "Body", "Red", V.zero, 0, 0, .026f, 0, .033f, .009f, .033f, .171f, .035f, .196f, .053f, .223f, .055f, .235f, .055f, .251f, 0, .251f);
        Group(l, "GripAnchor", 0, .11f, 0);
        Hit(l, .074f, .263f, .074f, 0, .131f);
        Pipe(l, "Collar", "Ivory", P(0, .227f, 0), P(0, .248f, 0), .0558f, 32);
        Pipe(l, "Lens", "Lens", P(0, .25f, 0), P(0, .262f, 0), .046f, 32);
        Pipe(l, "End cap", "Ivory", P(0, .008f, 0), P(0, .024f, 0), .034f, 24);
        B(l, "Switch", "Ivory", 0, .147f, -.034f, .019f, .039f, .009f, .004f, true);
        B(l, "Marker", "Ink", 0, .091f, -.033f, .022f, .058f, .002f);
        B(l, "Marker line", "Yellow", 0, .079f, -.035f, .016f, .008f, .002f);
        Bake(l);
        var c = Group(null, "EmergencyLightCabinet");
        B(c, "CabinetBody", "Wine", 0, 0, -.013f, .534f, .52f, .026f, .009f, true);
        Frame(c, "Frame", "Red", .533f, .52f, .024f, .166f, -.098f);
        B(c, "Header", "Red", 0, .205f, -.174f, .534f, .113f, .031f, .008f);
        Label(c, "Aid", 0, .205f, -.191f, .508f, .095f, "HeaderLabel");
        B(c, "Lower rail", "Red", 0, -.226f, -.174f, .53f, .061f, .023f, .004f);
        var mount = Group(c, "LampMounts");
        for (int i = -1; i <= 1; i++)
        {
            float x = i * .153f;
            B(mount, "Rest", "Slate", x, -.166f, -.084f, .085f, .014f, .124f, .004f);
            B(mount, "Spring", "Steel", x, -.064f, -.053f, .095f, .035f, .064f, .005f);
            Place("PortableLamp", c, x, -.157f, -.099f, 0, "Lamp_0" + (i + 2));
        }
        var pivot = Group(c, "PanelPivot", 0, .148f, -.182f);
        B(pivot, "FrontAcrylicPanel", "Clear", 0, -.171f, 0, .483f, .345f, .007f, .002f, true);
        B(pivot, "LiftTab", "Orange", .16f, -.34f, -.007f, .098f, .024f, .014f, .004f, true);
        foreach (float x in new[] { -.16f, .16f })
            Pipe(c, "Pivot", "Nickel", P(x - .034f, .146f, -.18f), P(x + .034f, .146f, -.18f), .006f);
        Bake(c);
    }
    static void Hydrant()
    {
        var t = Group(null, "IndoorHydrant");
        B(t, "CabinetBody", "Rail", 0, 0, -.016f, .846f, 1.39f, .032f, .007f, true);
        Frame(t, "Frame", "Steel", .85f, 1.4f, .039f, .226f, -.12f);
        B(t, "Annunciator", "Steel", 0, .51f, -.15f, .78f, .307f, .168f, .006f);
        Front(t, "Indicator ring", "Slate", 0, .537f, -.241f, .084f, .022f);
        Front(t, "Indicator", "Signal", 0, .537f, -.262f, .066f, .032f);
        Front(t, "Indicator cap", "Red", 0, .537f, -.282f, .051f, .012f);
        for (int i = -3; i <= 3; i++)
            B(t, "Vent", "Slate", -.243f, .524f + i * .018f, -.237f, .127f - .003f * i * i, .009f, .004f, .001f);
        Front(t, "Guard", "Ivory", .244f, .523f, -.239f, .054f, .021f);
        var alarm = Front(t, "AlarmButton", "Red", .244f, .523f, -.255f, .038f, .018f);
        Hit(alarm, 2, 1, 2);
        Group(t, "PressPoint", .244f, .523f, -.268f);
        B(t, "Door seam", "Seal", 0, .346f, -.207f, .762f, .015f, .051f);
        var door = Group(t, "Door", -.378f, -.159f, -.238f);
        B(door, "Stainless panel", "Steel", .378f, 0, 0, .752f, .993f, .028f, .006f, true);
        Label(door, "Fire", .378f, .085f, -.015f, .47f, .294f, "Label");
        B(door, "Latch plate", "Slate", .683f, -.015f, -.021f, .056f, .148f, .019f, .005f);
        B(door, "Handle", "Nickel", .683f, -.015f, -.044f, .023f, .123f, .03f, .008f, true);
        Front(door, "Key", "Dark", .683f, -.091f, -.023f, .008f, .014f);
        foreach (float y in new[] { -.53f, .21f })
            Pipe(t, "Hinge", "Nickel", P(-.381f, y - .063f, -.243f), P(-.381f, y + .063f, -.243f), .011f);
        var reel = Group(t, "HoseStorage", -.064f, -.259f, -.117f);
        for (int i = 0; i < 7; i++)
            Ring(reel, "Coil", "Cloth", V.zero, .052f + i * .037f, .018f);
        Join(reel);
        Front(t, "Hub", "Red", -.064f, -.259f, -.136f, .055f, .088f);
        Pipe(t, "Feed", "Gold", P(-.326f, .18f, -.098f), P(-.112f, .18f, -.098f), .035f);
        var val = Group(t, "Valve", -.161f, .18f, -.165f);
        Ring(val, "Wheel", "Red", V.zero, .088f, .009f);
        Pipe(val, "Spoke", "Red", P(-.084f, 0, 0), P(.084f, 0, 0), .009f);
        Pipe(val, "Spoke", "Red", P(0, -.084f, 0), P(0, .084f, 0), .009f);
        Join(val);
        Hit(val, .186f, .186f, .032f);
        var nozzle = Profile(t, "Nozzle", "Gold", P(.284f, -.411f, -.134f), 0, 0, .042f, 0, .042f, .06f, .03f, .068f, .014f, .32f, 0, .32f);
        Hit(nozzle, .079f, .32f, .079f, 0, .16f);
        B(t, "Nozzle rack", "Rail", .284f, -.261f, -.062f, .102f, .372f, .077f, .005f);
        foreach (float y in new[] { -.366f, -.176f })
            B(t, "Nozzle clip", "Steel", .284f, y, -.129f, .104f, .024f, .111f, .005f);
        B(t, "Hose spindle", "Rail", -.064f, -.259f, -.063f, .083f, .082f, .113f, .008f);
        Pipe(t, "Valve spindle", "Gold", P(-.161f, .18f, -.092f), P(-.161f, .18f, -.174f), .014f);
        Pipe(t, "Elbow", "Gold", P(-.322f, .18f, -.096f), P(-.322f, .18f, -.017f), .036f);
        Group(nozzle, "GripAnchor", 0, .105f, 0);
        Bake(t);
    }
}

