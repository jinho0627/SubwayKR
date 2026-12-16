using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;
using T=UnityEngine.Transform;
using V=UnityEngine.Vector3;
using M=UnityEngine.Material;
using static UnityEngine.Mathf;
public static partial class CarriageRevision {
    // Cross sections around the opening, running from the flat surround to the back of the recess.
    static Mesh WallLiner(bool sign)
    {
        var v = new List<V>();
        var normal = new List<V>();
        var uv = new List<Vector2>();
        var tris = new List<int>();
        const int seg = 9, count = (seg + 1) * 4;
        void Section(float half, float bottom, float top, float radius, float depth, float turn)
        {
            int start = v.Count;
            for (int k = 0; k < 4; k++)
            {
                float cx = (k == 0 || k == 3 ? 1 : -1) * (half - radius);
                float cy = k < 2 ? top - radius : bottom + radius;
                for (int j = 0; j <= seg; j++)
                {
                    float a = (k + j / (float)seg) * PI / 2;
                    V d = P(Cos(a), Sin(a), 0);
                    V pt = P(cx,cy,depth) + d * radius;
                    v.Add(pt);
                    normal.Add(V.back * Cos(turn) - d * Sin(turn));
                    uv.Add(sign ? new Vector2(.5f + pt.x / .222f, .5f + pt.y / .18f) :
                        new Vector2(pt.x + d.x * depth, pt.y + d.y * depth));
                }
            }
            if (start == 0) return;
            for (int j = 0; j < count; j++)
            {
                int i = start + j, next = start + (j+1) % count;
                Quad(tris,i-count,i,next,next-count);
            }
        }
        if (sign)
            Section(.111f,-.09f,.09f,.021f,0,0);
        else
        {
            Section(.357f,.003f,1.081f,.008f,.071f,-PI/2);
            Section(.357f,.003f,1.081f,.008f,.004f,-PI/2);
            Section(.353f,.007f,1.077f,.008f,0,0);
            Section(.237f,.039f,.826f,.085f,0,0);
            Section(.223f,.053f,.812f,.071f,.004f,PI/6);
            Section(.213f,.063f,.802f,.061f,.014f,PI/3);
            Section(.209f,.067f,.798f,.057f,.028f,PI/2);
            Section(.205f,.071f,.794f,.053f,.294f,PI/2);
            Section(.200f,.076f,.789f,.048f,.313f,PI/3);
            Section(.186f,.090f,.775f,.034f,.327f,PI/6);
            Section(.167f,.109f,.756f,.015f,.332f,0);
        }
        int center = v.Count;
        v.Add(sign ? V.zero : P(0,.4325f,.332f));
        normal.Add(V.back);
        uv.Add(sign ? new Vector2(.5f,.5f) : new Vector2(0,.4325f));
        for (int j = 0; j < count; j++)
            tris.AddRange(new[] {center, center-count+(j+1)%count, center-count+j});
        return Grid(v,normal,uv,tris);
    }
    static void Tank()
    {
        var t = Group(null, "RecessedExtinguisher");
        var shell = Shape(t, "Wall recess", Cache("EndWallLiner", () => WallLiner(false)), "CabinEnamel", V.zero);
        foreach (float s in new[] {-1f,1f})
            Hit(shell,.148f,1.07f,.33f,s*.283f,.54f,.165f);
        Hit(shell,.418f,.066f,.33f,0,.034f,.165f);
        Hit(shell,.418f,.281f,.33f,0,.939f,.165f);
        Hit(shell,.418f,.73f,.017f,0,.428f,.342f);
        Shape(shell, "ExtinguisherLabel", Cache("ExtPictogram", () => WallLiner(true)), "Sign_ExtIcon", P(0,.95f,-.003f));
        B(shell,"Sill", "Steel",0,.017f,-.001f,.704f,.027f,.007f,.002f);
        var old = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "Prefabs/ExtinguisherStation.prefab");
        var frame = Group(t, "StationMount", 0, .073f, .258f);
        frame.localScale = V.one * 1.14f;
        foreach (string name in new[] { "Extinguisher", "Bracket", "Foot", "Clamp band", "Lock" })
        {
            var src = old.transform.Find(name);
            var copy = Object.Instantiate(src.gameObject, frame, false).transform;
            copy.name = name;
            copy.localPosition = src.localPosition;
            copy.localScale = src.localScale;
            copy.localRotation = src.localRotation;
        }
        frame.Find("Clamp band").GetComponent<MeshRenderer>().sharedMaterial = mats["Steel"];
        B(frame, "Rear spacer", "Rail", 0, .213f, .036f, .122f, .392f, .044f, .002f);
        var band = Group(frame, "RetainingStrap", 0, .303f, -.112f);
        foreach (string n in new[] { "Clamp band", "Lock" })
            frame.Find(n).SetParent(band, true);
        Group(band, "GripAnchor", 0, 0, -.085f);
        Hit(band, .045f, .032f, .024f, 0, 0, -.082f);
        Bake(t);
    }
}

