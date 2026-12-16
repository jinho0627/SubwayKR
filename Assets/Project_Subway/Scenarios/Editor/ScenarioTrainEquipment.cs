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
        public static readonly string[] HideRules = { "EmergencyIntercom|15.5|16.5", "Extinguisher|15.5|16.5" };

        public static GameObject intercom, wallExtinguisher, recessedExtinguisher;
        static Material powder;

        public static void BuildPrefabs()
        {
            powder = ScenarioAssets.Particle("P_Powder", ScenarioAssets.ParticleTexture("SmokePuff", true), Color.white, false);
            intercom = Intercom();
            wallExtinguisher = WallExtinguisher();
            recessedExtinguisher = RecessedExtinguisher();
        }

        /// <summary>시나리오 씬에 객차 양 끝 장비를 놓는다.</summary>
        public static void Place(Transform root)
        {
            var g = ScenarioGeometry.Group(root, "Train emergency equipment (interactive)");
            // +Z 끝: 원래 자리 그대로 (원본은 숨김)
            Put(intercom, g, new V(12.622f, 1.487f, EndPlusZ), 0, "Intercom +Z");
            if (recessedExtinguisher) Put(recessedExtinguisher, g, new V(14.29f, .098f, 15.992f), 0, "Extinguisher +Z (recess)");
            // -Z 끝: 차량을 180° 돌린 위치 (벽 부착형 소화기 받침대)
            float ix = 2 * CarAxisX - 12.622f;
            // +Z 쪽처럼 인터폰 뒤 세로 장착판
            ScenarioGeometry.Box(g, "Intercom mount -Z", ScenarioAssets.Env("LightGrey", new Color(.78f, .79f, .8f)), new V(ix, 1.653f, EndMinusZ + .006f), new V(.238f, 1.178f, .012f));
            Put(intercom, g, new V(ix, 1.487f, EndMinusZ + .012f), 180, "Intercom -Z");
            // 좌석 끝과 연결문 사이 하부 패널 앞 (좌석과 겹치지 않는 자리)
            Put(wallExtinguisher, g, new V(12.56f, .008f, EndMinusZ - .043f), 180, "Extinguisher -Z (wall)");
        }

        static void Put(GameObject prefab, Transform parent, V pos, float yaw, string name)
        {
            if (!prefab) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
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
