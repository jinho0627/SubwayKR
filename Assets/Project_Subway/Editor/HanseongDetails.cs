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
    static void Finish(T car, T lights)
    {
        Palette();
        Inside(car);
        Save();
        Write("Equipment saved");
        var station = Group(null, "02  Hanseong | Station");
        Tunnel(station);
        Hall(station, lights);
        Stairs(station, lights);
        Pose(P(17.23f, 1.58f, -1.93f), P(17.835f, 1.47f, 4.23f), 70);
    }
    static void MoreViews()
    {
        Shot("04_Call", P(13.04f, 1.57f, 15.14f), P(12.63f, 1.555f, 15.85f), 47);
        Shot("05_Tank", P(13.46f, .54f, 15.13f), P(13.925f, .32f, 15.81f), 51);
        Shot("06_Cock", P(14.08f, .5f, 3.29f), P(14.738f, .258f, 3.552f), 38);
        Shot("08_Platform", P(17.23f, 1.58f, -1.93f), P(17.835f, 1.47f, 4.23f), 70);
        Shot("09_PSD", P(19.747f, 1.48f, 2.543f), P(15.159f, 1.53f, 2.543f), 46);
        Shot("10_Equipment", P(18.68f, 1.42f, 5.17f), P(20.66f, 1.23f, 5.53f), 60);
        Shot("11_Stairs", P(16.72f, 1.47f, 3.56f), P(20.85f, 1.63f, 3.56f), 51);
        Shot("12_Exit", P(25.954f, 4.054f, 2.254f), P(29.465f, 4.295f, 2.543f), 62);
        Shot("13_Tunnel", P(10.983f, 1.074f, -9.85f), P(11.151f, 1.462f, -1.15f), 80);
        Shot("16_Track", P(13.23f, .52f, -12.99f), P(13.28f, .859f, -18.12f), 87);
        Shot("17_DoorA", P(17.87f, 1.51f, -4.727f), P(15.15f, 1.51f, -4.727f), 68);
        Shot("18_DoorC", P(17.87f, 1.51f, 9.8376f), P(15.15f, 1.51f, 9.8376f), 68);
        Shot("14_Lamps", P(19.65f, 1.399f, 4.778f), P(20.55f, 1.315f, 4.995f), 41);
        var closed = GameObject.Find("IndoorHydrant").transform.Find("Door").GetComponentsInChildren<MeshRenderer>();
        try
        {
            foreach (var r in closed)
                r.forceRenderingOff = true;
            Shot("19_Hydrant_Inspection", P(19.32f, 1.11f, 5.71f), P(20.68f, 1.01f, 5.882f), 66);
        }
        finally { foreach (var r in closed) r.forceRenderingOff = false; }
        Shot("20_MidLanding", P(23.32f, 2.72f, 2.16f), P(28.86f, 4.17f, 2.56f), 67);
        Shot("15_Overview", P(17.177f, 1.65f, 8.63f), P(18.05f, 1.452f, 2.475f), 71);
        Shot("01_Car", P(13.28f, 1.57f, 4.6f), P(13.26f, 1.34f, 13.5f), 69);
        Shot("07_CabinWide", P(13.24f, 1.61f, -4.74f), P(13.22f, 1.32f, 10), 67);
    }
}




