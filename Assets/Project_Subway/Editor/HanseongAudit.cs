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
    [MenuItem("Tools/Hanseong/Check saved scene")]
    static void Audit()
    {
        var s = SceneManager.GetActiveScene();
        if (s.path != SceneFile)
            return;
        var ts = s.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<T>(true)).ToArray();
        var rs = ts.Select(t => t.GetComponent<MeshRenderer>()).Where(r => r).ToArray();
        Write("CHECK " + s.path + " dirty=" + s.isDirty);
        foreach (string id in new[] { "PlatformScreenDoors", "DoorLeft", "DoorRight", "DoorCock", "HingePivot", "CockHandle", "CallButton", "Extinguisher", "Lever", "SafetyPin", "Hose", "Nozzle", "IndoorHydrant", "HoseStorage", "Valve", "EmergencyLightCabinet", "FrontAcrylicPanel", "Lamp_01", "Lamp_02", "Lamp_03", "PanelPivot", "GripAnchor", "PressPoint" })
            Write(id + " = " + ts.Count(t => t.name == id));
        var panels = ts.Where(t => t.name == "PlatformScreenDoors").ToArray();
        foreach (var r in rs.Where(r => r.name == "polySurface1240"))
        {
            var screen = panels.OrderBy(t => Abs(t.position.z - r.bounds.center.z)).First();
            float middle = (screen.Find("DoorLeft").position.z + screen.Find("DoorRight").position.z) * .5f;
            Write("Alignment: train " + r.bounds.center.ToString("F5") + " / PSD " + screen.position.ToString("F5") + " / centre delta = " + Abs(middle - r.bounds.center.z).ToString("F6") + " m");
        }
        var floor = rs.First(r => r.name.StartsWith("Train_Floor"));
        var platform = rs.First(r => r.name == "Granite tiles");
        Write("Floor Y = " + floor.bounds.max.y.ToString("F6") + " platform Y = " + platform.bounds.max.y.ToString("F6"));
        Write("Colliders = " + ts.Sum(t => t.GetComponents<Collider>().Length) + " / Rigidbody = " + ts.Count(t => t.GetComponent<Rigidbody>() != null) + " / Cameras = " + ts.Count(t => t.GetComponent<Camera>() != null));
        Write("Steps = " + ts.Count(t => t.name.StartsWith("Step ")));
        Write("Missing scripts = " + ts.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));
        Write("Portable lamp connections: " + string.Join(", ", ts.Where(t => t.name.StartsWith("Lamp_0")).Select(t => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject))));
    }
}
