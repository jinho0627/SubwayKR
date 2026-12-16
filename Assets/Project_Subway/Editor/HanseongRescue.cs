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
    static void Intercom()
    {
        var t = Group(null, "EmergencyIntercom");
        B(t, "Body", "Porcelain", 0, 0, -.022f, .207f, .334f, .044f, .009f, true);
        B(t, "Gasket", "Slate", 0, 0, -.044f, .201f, .323f, .004f, .002f);
        var piv = Group(t, "CoverPivot", .10f, 0, -.045f);
        var face = Group(piv, "Cover", -.10f, 0, 0);
        B(face, "Enamel", "Porcelain", 0, 0, -.006f, .197f, .319f, .014f, .005f, true);
        B(face, "Handle", "Seal", -.063f, .014f, -.022f, .022f, .113f, .021f, .004f, true);
        B(face, "Latch", "Steel", -.063f, -.023f, -.034f, .011f, .014f, .004f, .001f);
        B(face, "Bezel", "Red", .024f, .046f, -.014f, .083f, .108f, .007f, .003f);
        B(face, "Window", "Dark", .024f, .046f, -.018f, .074f, .098f, .005f, .002f);
        var sp = Group(face, "Speaker", .024f, .046f, -.021f);
        for (int i = -4; i <= 4; i++)
            B(sp, "Grille", "Slate", 0, i * .009f, 0, .058f - Abs(i) * .004f, .0045f, .003f, .001f);
        Front(face, "Ring", "Nickel", .024f, -.044f, -.017f, .025f, .009f);
        var button = Front(face, "CallButton", "Red", .024f, -.044f, -.025f, .018f, .012f);
        Hit(button, 2, 1, 2);
        Group(face, "PressPoint", .024f, -.044f, -.032f);
        Label(face, "Call", 0, -.111f, -.014f, .174f, .054f, "Label");
        B(t, "Signboard", "Red", 0, .248f, -.013f, .201f, .144f, .018f, .007f);
        Label(t, "SOS", 0, .226f, -.023f, .183f, .086f);
        var phone = Group(t, "Telephone", 0, .288f, -.024f);
        phone.localRotation = Quaternion.Euler(0, 0, 21);
        B(phone, "Spine", "Ivory", 0, 0, 0, .061f, .012f, .004f, .002f);
        foreach (int s in new[] { -1, 1 })
            B(phone, "Cup", "Ivory", s * .032f, -.007f, 0, .018f, .027f, .004f, .002f);
        Bake(t);
    }
    static void Cock()
    {
        var t = Group(null, "DoorCock");
        B(t, "Frame", "Steel", 0, 0, -.008f, .311f, .217f, .016f, .006f, true);
        B(t, "Inset", "Seal", 0, 0, -.017f, .275f, .18f, .006f);
        Front(t, "Axle", "Gold", 0, 0, -.029f, .026f, .026f);
        var valve = Group(t, "CockHandle", 0, 0, -.04f);
        B(valve, "Grip", "Red", 0, -.027f, 0, .021f, .091f, .022f, .006f, true);
        var pivot = Group(t, "HingePivot", 0, .09f, -.058f);
        B(pivot, "Cover", "Red", 0, -.09f, 0, .264f, .172f, .014f, .005f, true);
        Frame(t, "Return", "Slate", .272f, .18f, .006f, .04f, -.034f);
        Label(pivot, "Cock", 0, -.084f, -.008f, .221f, .106f, "InstructionLabel");
        Front(pivot, "Latch", "Nickel", 0, -.157f, -.014f, .011f, .018f);
        foreach (int s in new[] { -1, 1 })
        {
            Pipe(t, "Hinge", "Nickel", P(.055f * s, .09f, -.058f), P(.11f * s, .09f, -.058f), .008f);
            for (int j = -1; j <= 1; j += 2)
                Front(t, "Bolt", "Slate", s * .145f, j * .09f, -.017f, .004f, .006f);
        }
        Bake(t);
    }
    static void Extinguisher()
    {
        var t = Group(null, "ExtinguisherStation");
        B(t, "Bracket", "Slate", 0, .21f, -.008f, .126f, .403f, .058f, .006f, true);
        B(t, "Foot", "Rail", 0, .007f, -.1f, .178f, .014f, .194f, .006f);
        var e = Group(t, "Extinguisher", 0, .017f, -.112f);
        Profile(e, "ExtinguisherBody", "Red", V.zero, 0, 0, .058f, 0, .07f, .009f, .074f, .023f, .074f, .324f, .072f, .341f, .066f, .356f, .055f, .37f, .036f, .379f, .024f, .383f, .024f, .396f, 0, .396f);
        Hit(e, .151f, .398f, .151f, 0, .20f, 0);
        Pipe(e, "Rubber foot", "Seal", V.zero, P(0, .025f, 0), .075f, 32);
        Pipe(e, "Neck", "Gold", P(0, .387f, 0), P(0, .435f, 0), .022f, 24);
        Pipe(e, "Handle", "Slate", P(0, .422f, 0), P(.108f, .394f, 0), .012f);
        var lever = Group(e, "Lever", -.016f, .444f, 0);
        B(lever, "Paddle", "Red", .065f, .01f, 0, .146f, .016f, .03f, .006f, true).localRotation = Quaternion.Euler(0, 0, 8);
        Group(e, "GripAnchor", .055f, .43f, 0);
        var pin = Group(e, "SafetyPin", .004f, .437f, -.023f);
        Pipe(pin, "Pin", "Nickel", V.zero, P(0, 0, .046f), .003f);
        Ring(pin, "Ring", "Gold", P(-.016f, 0, 0), .016f, .0024f);
        Hit(pin, .04f, .04f, .015f, -.014f);
        Front(e, "PressureGauge", "Gold", 0, .409f, -.03f, .025f, .022f);
        Front(e, "Dial", "Ivory", 0, .409f, -.042f, .022f, .003f);
        Label(e, "Gauge", 0, .409f, -.044f, .031f, .031f);
        var hose = Tube(e, "Hose", "Seal", .009f, P(-.016f, .415f, 0), P(-.057f, .419f, 0), P(-.09f, .406f, -.01f), P(-.107f, .377f, -.014f), P(-.107f, .318f, -.014f), P(-.098f, .183f, -.014f));
        var nozzle = Pipe(hose, "Nozzle", "Slate", P(-.098f, .186f, -.014f), P(-.095f, .105f, -.014f), .015f);
        Hit(nozzle, 2, 1, 2);
        Label(e, "Tank", 0, .186f, -.075f, .086f, .118f);
        Pipe(t, "Clamp band", "Slate", P(0, .29f, -.112f), P(0, .317f, -.112f), .077f, 32);
        B(t, "Lock", "Steel", 0, .303f, -.192f, .032f, .031f, .01f, .003f);
        B(t, "Marker plate", "Red", 0, .578f, .011f, .187f, .065f, .051f, .003f);
        Label(t, "Ext", 0, .578f, -.016f, .183f, .061f);
        Bake(t);
    }
    static void Inside(T car)
    {
        Intercom();
        Cock();
        Extinguisher();
        var kit = Group(car, "Emergency equipment");
        B(kit, "Frame mount", "LightGrey", 12.622f, 1.653f, 15.88f, .238f, 1.178f, .06f, .005f);
        Place("EmergencyIntercom", kit, 12.622f, 1.487f, 15.847f);
        Place("ExtinguisherStation", kit, 13.914f, .008f, 15.89f);
        foreach (float z in stops)
            Place("DoorCock", kit, 14.763f, .263f, z + 1.01f, 90);
    }
}

