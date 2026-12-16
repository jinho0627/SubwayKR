using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;

namespace SubwayVR.Scenarios.EditorTools
{
    /// <summary>
    /// 열차 객실 양 끝의 비상인터폰·소화기를 VR 로 조작할 수 있게 만든다.
    /// 환경 씬의 원본 모델(프리팹)을 복사해 상호작용 부품을 붙이고, 시나리오 씬에 양 끝(+Z, -Z) 모두 배치한다.
    /// 환경 씬에 있던 +Z 쪽 원본은 시나리오 정의의 숨김 규칙으로 가린다.
    /// </summary>
    static class ScenarioTrainEquipment
    {
        const string IntercomSrc = "Assets/Project_Subway/Prefabs/EmergencyIntercom.prefab";
        const string WallStationSrc = "Assets/Project_Subway/Prefabs/ExtinguisherStation.prefab";
        const string RecessedSrc = "Assets/Project_Subway/Revision/Prefabs/RecessedExtinguisher.prefab";

        // 객차 끝 벽면 (환경 씬 측정값)
        public const float EndPlusZ = 15.847f, EndMinusZ = -10.822f, CarAxisX = 13.27f;

        /// <summary>환경 씬에서 숨길 원본 (+Z 끝 인터폰·소화기). 복사본으로 대체된다.</summary>
        public static readonly string[] HideRules =
        {
            "EmergencyIntercom|15.5|16.5", "Extinguisher|15.5|16.5",
            // -Z 끝: 소화기 수납 홈을 판 복사본으로 바꿔 끼우는 벽·좌석 하부, 치우는 끝 좌석 한 칸
            "polySurface1392|-12|-10|11|15", "polySurface1383|-12|-10|11|15",
            "polySurface1292|-11|-5|11|12.6", "polySurface1314|-11|-10|11|12.6", "polySurface1313|-11|-10|11|12.6",
        };

        // +Z 끝(개조 완료)을 -Z 끝으로 옮기는 대칭: x' = MirrorX - x, z' = MirrorZ - z (차량을 180° 돌린 것)
        const float MirrorX = 26.546f, MirrorZ = 5.024f;
        static V Mirror(V p) => new V(MirrorX - p.x, p.y, MirrorZ - p.z);

        public static GameObject intercom, wallExtinguisher, recessedExtinguisher, rearRecess;
        static Material powder;

        public static void BuildPrefabs()
        {
            powder = ScenarioAssets.Particle("P_Powder", ScenarioAssets.ParticleTexture("SmokePuff", true), Color.white, false);
            intercom = Intercom();
            wallExtinguisher = WallExtinguisher();
            recessedExtinguisher = RecessedExtinguisher();
            rearRecess = RearRecess();
        }

        /// <summary>시나리오 씬에 객차 양 끝 장비를 놓는다.</summary>
        public static void Place(Transform root)
        {
            var g = ScenarioGeometry.Group(root, "Train emergency equipment (interactive)");
            // +Z 끝: 원래 자리 그대로 (원본은 숨김)
            Put(intercom, g, new V(12.622f, 1.487f, EndPlusZ), 0, "Intercom +Z");
            if (recessedExtinguisher) Put(recessedExtinguisher, g, new V(14.29f, .098f, 15.992f), 0, "Extinguisher +Z (recess)");
            // -Z 끝: 차량을 180° 돌린 위치. 소화기는 +Z 처럼 벽 수납 홈 안에 (끝 좌석 한 칸 자리)
            float ix = MirrorX - 12.622f;
            // +Z 쪽처럼 인터폰 뒤 세로 장착판
            ScenarioGeometry.Box(g, "Intercom mount -Z", ScenarioAssets.Env("LightGrey", new Color(.78f, .79f, .8f)), new V(ix, 1.653f, EndMinusZ + .006f), new V(.238f, 1.178f, .012f));
            Put(intercom, g, new V(ix, 1.487f, EndMinusZ + .012f), 180, "Intercom -Z");
            if (rearRecess)
            {
                Put(rearRecess, g, V.zero, 0, "End wall recess -Z");
                Put(recessedExtinguisher, g, Mirror(new V(14.29f, .098f, 15.992f)), 180, "Extinguisher -Z (recess)");
            }
            else Put(wallExtinguisher, g, new V(12.56f, .008f, EndMinusZ - .043f), 180, "Extinguisher -Z (wall)");
        }

        static void Put(GameObject prefab, Transform parent, V pos, float yaw, string name)
        {
            if (!prefab) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        }

        // ---------------- -Z 끝 벽 수납 홈 ----------------
        // Revision 이 +Z 끝에 한 개조(끝 좌석 한 칸 치우기, 좌석 하부·끝벽에 홈 파기, 수납함 넣기)를 -Z 끝에 똑같이 한다.
        // 환경 씬은 고치지 않고, 홈을 판 복사본을 시나리오 씬에 두고 원본은 숨김 규칙으로 가린다.
        static GameObject RearRecess()
        {
            var env = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenarioBuilder.EnvScene);
            bool opened = false;
            if (!env.isLoaded) { env = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenarioBuilder.EnvScene, UnityEditor.SceneManagement.OpenSceneMode.Additive); opened = true; }
            try
            {
                var rs = env.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).ToList();
                MeshRenderer Pick(string n, System.Func<Bounds, bool> f) => rs.FirstOrDefault(r => r.name == n && f(r.bounds));
                var wallA = Pick("polySurface1392", b => b.center.z < 0);
                var wallB = Pick("polySurface1383", b => b.center.z < 0);
                var ped = Pick("polySurface1292", b => b.min.z < -10.5f && b.center.x < 12.6f);
                var panelSrc = Pick("Seat pedestal end", b => true);
                if (!wallA || !wallB || !ped) { Debug.LogWarning("[SubwayVR] -Z 끝 벽/좌석을 찾지 못해 벽 부착형 소화기로 대체"); return null; }

                var root = new GameObject("EndWallRecess_Rear").transform;
                // +Z: 벽 홈 (13.97,.043,15.76)-(14.61,1.046,16.31), 좌석 하부 (13.7,-.3,15.204)-(15.2,.6,16.3), 좌석 끝 15.204
                const float seatEnd = -10.086f;
                Cut(root, wallA, Box(new V(13.97f, .043f, 15.76f), new V(14.61f, 1.046f, 16.31f)), "RearWall_1392");
                Cut(root, wallB, Box(new V(13.97f, .043f, 15.76f), new V(14.61f, 1.046f, 16.31f)), "RearWall_1383");
                Cut(root, ped, new Bounds { min = new V(11.3f, -.3f, -11.3f), max = new V(12.9f, .6f, seatEnd) }, "RearPedestal_1292");
                // 좌석 하부 끝 마감판
                var panel = ScenarioGeometry.Box(root, "Seat pedestal end -Z", panelSrc ? panelSrc.sharedMaterial : ScenarioAssets.Env("LightGrey", Color.white),
                    new V(Mirror(new V(14.41f, 0, 0)).x, .187f, seatEnd - .007f), new V(.716f, .362f, .019f), true);
                // 수납함 (오목한 안쪽 면, 턱, 표지) - 소화기는 따로 놓음
                var shell = Unpacked(RecessedSrc);
                if (shell)
                {
                    var e = Find(shell.transform, "Extinguisher");
                    if (e) Object.DestroyImmediate(e.gameObject);
                    shell.name = "RecessedExtinguisher -Z";
                    shell.transform.SetParent(root, false);
                    shell.transform.SetPositionAndRotation(Mirror(new V(14.29f, .006f, 15.862f)), Quaternion.Euler(0, 180, 0));
                }
                return Save(root.gameObject, "EndWallRecess_Rear");
            }
            finally { if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(env, true); }
        }

        /// <summary>+Z 좌표로 적은 상자를 -Z 끝으로 옮긴 Bounds.</summary>
        static Bounds Box(V lo, V hi)
        {
            V a = Mirror(lo), b = Mirror(hi);
            return new Bounds { min = V.Min(a, b), max = V.Max(a, b) };
        }

        /// <summary>원본 렌더러를 같은 위치에 복사하고, 상자 영역을 도려낸 메시를 씌운다 (Revision 의 Pocket 과 같은 방식).</summary>
        static void Cut(Transform parent, MeshRenderer src, Bounds box, string id)
        {
            var tr = src.transform;
            var mesh = src.GetComponent<MeshFilter>().sharedMesh;
            var vs = mesh.vertices; var ns = mesh.normals; var uv = mesh.uv;
            bool hasN = ns != null && ns.Length == vs.Length, hasUv = uv != null && uv.Length == vs.Length;
            var world = vs.Select(v => tr.TransformPoint(v)).ToArray();
            var points = new System.Collections.Generic.List<V>();
            var norms = new System.Collections.Generic.List<V>();
            var coords = new System.Collections.Generic.List<Vector2>();
            var subs = new System.Collections.Generic.List<System.Collections.Generic.List<int>>();
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                var tris = new System.Collections.Generic.List<int>();
                subs.Add(tris);
                var ix = mesh.GetTriangles(sm);
                for (int f = 0; f < ix.Length; f += 3)
                {
                    var poly = new System.Collections.Generic.List<(V w, V n, Vector2 u)>();
                    for (int k = 0; k < 3; k++) { int i = ix[f + k]; poly.Add((world[i], hasN ? ns[i] : V.up, hasUv ? uv[i] : Vector2.zero)); }
                    for (int k = 0; k < 6 && poly.Count > 2; k++)
                    {
                        int axis = k / 2; float sign = k % 2 == 0 ? 1 : -1;
                        float d = sign > 0 ? box.min[axis] : box.max[axis];
                        var inside = new System.Collections.Generic.List<(V w, V n, Vector2 u)>();
                        var outside = new System.Collections.Generic.List<(V w, V n, Vector2 u)>();
                        for (int j = 0; j < poly.Count; j++)
                        {
                            var a = poly[j]; var b = poly[(j + 1) % poly.Count];
                            float da = (a.w[axis] - d) * sign, db = (b.w[axis] - d) * sign;
                            (da >= 0 ? inside : outside).Add(a);
                            if ((da >= 0) != (db >= 0))
                            {
                                float t = da / (da - db);
                                var e = (V.Lerp(a.w, b.w, t), V.Lerp(a.n, b.n, t).normalized, Vector2.Lerp(a.u, b.u, t));
                                inside.Add(e); outside.Add(e);
                            }
                        }
                        if (outside.Count >= 3)
                        {
                            int start = points.Count;
                            foreach (var c in outside) { points.Add(tr.InverseTransformPoint(c.w)); norms.Add(c.n); coords.Add(c.u); }
                            for (int a = 2; a < outside.Count; a++) tris.AddRange(new[] { start, start + a - 1, start + a });
                        }
                        poly = inside;
                    }
                }
            }
            var m = new Mesh { name = id, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(points); m.SetNormals(norms); m.SetUVs(0, coords);
            m.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i);
            m.RecalculateBounds(); m.RecalculateTangents();
            string path = ScenarioAssets.Out + "Meshes/" + id + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old) { EditorUtility.CopySerialized(m, old); m = old; } else AssetDatabase.CreateAsset(m, path);

            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(tr.position, tr.rotation);
            go.transform.localScale = tr.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterials = src.sharedMaterials;
            go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        static GameObject Unpacked(string path)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!src) { Debug.LogWarning("[SubwayVR] 원본 없음 " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetPositionAndRotation(V.zero, Quaternion.identity);
            return go;
        }

        static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        // ---------------- 인터폰 ----------------
        static GameObject Intercom()
        {
            var go = Unpacked(IntercomSrc);
            if (!go) return null;
            go.name = "TrainIntercom_Interactive";
            var t = go.transform;
            var button = Find(t, "CallButton");
            var call = go.AddComponent<IntercomCall>();
            call.buttonVisual = button;
            var window = Find(t, "Window");
            call.indicator = window ? window.GetComponent<Renderer>() : null;
            if (button)
            {
                // 손이 먼저 닿도록 버튼 앞쪽으로 조금 큰 판정 상자
                var hit = new GameObject("CallButton_Hit");
                hit.transform.SetParent(button.parent, false);
                hit.transform.localPosition = button.localPosition + new V(0, 0, -.012f);
                var box = hit.AddComponent<BoxCollider>();
                box.size = new V(.06f, .06f, .04f);
                var si = hit.AddComponent<XRSimpleInteractable>();
                call.callButton = si;
            }
            return Save(go, "TrainIntercom_Interactive");
        }

        // ---------------- 소화기 ----------------
        static GameObject WallExtinguisher()
        {
            var go = Unpacked(WallStationSrc);
            if (!go) return null;
            go.name = "TrainExtinguisher_Wall";
            var e = Find(go.transform, "Extinguisher");
            if (e) MakeInteractive(e);
            return Save(go, "TrainExtinguisher_Wall");
        }

        static GameObject RecessedExtinguisher()
        {
            var go = Unpacked(RecessedSrc);
            if (!go) return null;
            var e = Find(go.transform, "Extinguisher");
            if (!e) { Object.DestroyImmediate(go); return null; }
            // 벽 오목부(환경 씬에 그대로 남음)에서 소화기만 떼어 쓴다
            e.SetParent(null, true);
            Object.DestroyImmediate(go);
            e.position = V.zero;
            e.rotation = Quaternion.identity;
            e.name = "TrainExtinguisher_Recessed";
            MakeInteractive(e);
            return Save(e.gameObject, "TrainExtinguisher_Recessed");
        }

        static void MakeInteractive(Transform e)
        {
            var pin = Find(e, "SafetyPin");
            var lever = Find(e, "Lever");
            var nozzle = Find(e, "Nozzle");
            var grip = e.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GripAnchor" && t.parent == e) ?? Find(e, "GripAnchor");

            // 몸통 충돌체 (핀·노즐 것은 각자의 상호작용용으로 분리)
            bool Under(Component c, Transform p) => p && (c.transform == p || c.transform.IsChildOf(p));
            var bodyCols = e.GetComponentsInChildren<Collider>(true).Where(c => !Under(c, pin) && !Under(c, nozzle)).ToList();
            if (bodyCols.Count == 0)
            {
                var b = e.gameObject.AddComponent<CapsuleCollider>();
                b.center = new V(0, .2f, 0); b.height = .4f; b.radius = .075f;
                bodyCols.Add(b);
            }
            if (pin && !pin.GetComponentInChildren<Collider>())
            {
                var pb = pin.gameObject.AddComponent<BoxCollider>();
                pb.size = new V(.045f, .045f, .05f);
            }
            if (nozzle && !nozzle.GetComponentInChildren<Collider>())
                nozzle.gameObject.AddComponent<CapsuleCollider>().radius = .02f;

            var rb = e.gameObject.AddComponent<Rigidbody>();
            rb.mass = 4.5f;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var grab = e.gameObject.AddComponent<XRGrabInteractable>();
            grab.colliders.Clear();
            grab.colliders.AddRange(bodyCols);
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.useDynamicAttach = !grip;
            grab.attachTransform = grip;
            grab.throwOnDetach = false;
            grab.retainTransformParent = false;

            var tool = e.gameObject.AddComponent<ExtinguisherTool>();
            tool.safetyPin = pin;
            tool.lever = lever;
            tool.leverAxis = V.forward;
            tool.leverPressAngle = -12;
            tool.nozzle = nozzle;
            tool.powderMaterial = powder;
            if (pin) tool.pinHandle = pin.gameObject.AddComponent<XRSimpleInteractable>();
            if (nozzle) tool.nozzleHandle = nozzle.gameObject.AddComponent<XRSimpleInteractable>();
        }

        static GameObject Save(GameObject go, string file)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            return ScenarioVfxBuilder.SavePrefab(go, file);
        }
    }
}
