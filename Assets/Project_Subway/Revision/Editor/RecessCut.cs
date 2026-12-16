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
    // Subtract an axis-aligned pocket from the local copy, interpolating the original UVs and normals.
    struct Corner
    {
        public V world, normal; public Vector2 uv;
        public Corner(V w, V n, Vector2 u)
        {
            world = w;
            normal = n;
            uv = u;
        }
        public Corner To(Corner b, float t) => new Corner(V.Lerp(world, b.world, t), V.Lerp(normal, b.normal, t).normalized, Vector2.Lerp(uv, b.uv, t));
    }
    static void Pocket(MeshRenderer r, V lo, V hi, string id)
    {
        var filter = r.GetComponent<MeshFilter>();
        var src = filter.sharedMesh;
        if (src.subMeshCount != 1)
            throw new Exception("Unexpected surface groups " + id);
        var tr = r.transform;
        var vs = src.vertices;
        var ns = src.normals;
        var uv = src.uv;
        var ix = src.triangles;
        var cv = vs.Select((v, i) => new Corner(tr.TransformPoint(v), ns[i], uv[i])).ToArray();
        var points = new List<V>();
        var norms = new List<V>();
        var coord = new List<Vector2>();
        var tris = new List<int>();
        void Add(List<Corner> poly)
        {
            if (poly.Count < 3)
                return;
            int start = points.Count;
            foreach (var c in poly)
            {
                points.Add(tr.InverseTransformPoint(c.world));
                norms.Add(c.normal);
                coord.Add(c.uv);
            }
            for (int a = 2; a < poly.Count; a++)
                tris.AddRange(new[] { start, start + a - 1, start + a });
        }
        for (int f = 0; f < ix.Length; f += 3)
        {
            var poly = new List<Corner> { cv[ix[f]], cv[ix[f + 1]], cv[ix[f + 2]] };
            for (int k = 0; k < 6 && poly.Count > 2; k++)
            {
                int axis = k / 2;
                float sign = k % 2 == 0 ? 1 : -1;
                float d = sign > 0 ? lo[axis] : hi[axis];
                var inside = new List<Corner>();
                var outside = new List<Corner>();
                for (int j = 0; j < poly.Count; j++)
                {
                    var a = poly[j];
                    var b = poly[(j + 1) % poly.Count];
                    float da = (a.world[axis] - d) * sign, db = (b.world[axis] - d) * sign;
                    (da >= 0 ? inside : outside).Add(a);
                    if ((da >= 0) != (db >= 0))
                    {
                        var edge = a.To(b, da / (da - db));
                        inside.Add(edge);
                        outside.Add(edge);
                    }
                }
                Add(outside);
                poly = inside;
            }
        }
        if (points.Count < 3)
            throw new Exception("Invalid cut " + id);
        var m = new Mesh();
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(points);
        m.SetNormals(norms);
        m.SetUVs(0, coord);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        m.RecalculateTangents();
        filter.sharedMesh = Asset(m, "Meshes/" + id + ".asset");
        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
        var collider = r.GetComponent<BoxCollider>();
        if (collider && collider.enabled)
        {
            var old = collider.bounds;
            collider.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            var block = Group(equip, id + " | shell colliders");
            V min = old.min, max = old.max;
            // The third pedestal is cut at both ends. Clip its replacement colliders to the retained seat row.
            if (id == "Vent_3")
                max.z = Min(max.z, seatEnd);
            for (int a = 0; a < 3; a++)
            {
                void Piece(V l, V h)
                {
                    var size = h - l;
                    if (Min(size.x, size.y, size.z) < .001f)
                        return;
                    var part = Group(block, "Wall");
                    part.position = (l + h) / 2;
                    Hit(part, size.x, size.y, size.z);
                }
                V b = max;
                b[a] = Min(max[a], lo[a]);
                Piece(min, b);
                V c = min;
                c[a] = Max(min[a], hi[a]);
                Piece(c, max);
                min[a] = Max(min[a], lo[a]);
                max[a] = Min(max[a], hi[a]);
                if (max[a] <= min[a])
                    break;
            }
        }
        Log(id + " original triangles " + ix.Length / 3 + " cut triangles " + tris.Count / 3);
    }
    static void CutSeatEnd(float z, int index)
    {
        var side = Objects<MeshRenderer>().Single(o => o.name == "Seet_Side" && Abs(o.bounds.center.z - (z + 1.2064f)) < .02f && o.bounds.center.x > 14);
        float face = side.bounds.min.z;
        var heater = Objects<MeshRenderer>().Single(o => o.name == "Heater" && Abs(o.bounds.min.z - face) < .12f && o.bounds.center.x > 14);
        var lo = P(14.222f, .084f, face - .058f);
        var hi = P(14.578f, .311f, face + .187f);
        Pocket(side, lo, hi, "Divider_" + index);
        Pocket(heater, lo, hi, "Vent_" + index);
        Place("SeatCock", equip, 14.4f, .1975f, face - .002f);
        Place("ArrowPlate", equip, 14.765f, .227f, z + 1.009f, 90);
        Place("EmergencyDial", equip, 14.769f, 1.595f, z + .994f, 90);
        Log("Opening " + index + " " + lo.ToString("F4") + " ... " + hi.ToString("F4"));
    }
    const float seatEnd = 15.204f;
    static void SeatBay()
    {
        var seat = Objects<MeshRenderer>().Single(r => r.name == "polySurface1167" && r.bounds.center.z > 15 && r.bounds.center.x > 14);
        seat.gameObject.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(seat.gameObject);
        var heater = Objects<MeshRenderer>().Single(o => o.name == "Heater" && o.bounds.center.z > 13 && o.bounds.center.x > 14);
        Pocket(heater, P(13.7f, -.3f, seatEnd), P(15.2f, .6f, 16.3f), "Vent_3_End");
        B(equip, "Seat pedestal end", "CabinEnamel", 14.41f, .187f, 15.211f, .716f, .362f, .019f, .005f, true);
        foreach (string n in new[] { "polySurface1383", "polySurface1392" })
        {
            var wall = Objects<MeshRenderer>().Single(o => o.name == n && o.bounds.center.z > 15);
            Pocket(wall, P(13.97f, .043f, 15.76f), P(14.61f, 1.046f, 16.31f), "EndWall_" + n);
        }
        Place("RecessedExtinguisher", equip, 14.29f, .006f, 15.862f);
    }
}


