// 교육용 씬 빌더 (1/2): XR Rig 정리, 자막 HUD, 마스크 착용 시야.
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Unity.XR.CoreUtils;

namespace SubwayEdu.EditorTools
{
    public class EduRig
    {
        public GameObject root;
        public Camera cam;
        public NearFarInteractor left, right;
        public XRRayInteractor teleportRay;
        public TeleportationProvider teleportProvider;
        public ContinuousMoveProvider move;
        public EduTeleport teleport;
        public EduMaskVision vision;
    }

    public static class EduRigHud
    {
        const string RigPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const string FontPath = "Assets/Project_Subway/VR/Resources/Fonts/NotoSansKR.ttf";
        public static Font KFont => AssetDatabase.LoadAssetAtPath<Font>(FontPath);

        static void Kill(Component c) { if (c) Object.DestroyImmediate(c); }
        static void KillByName(GameObject g, params string[] typeNames)
        {
            foreach (var c in g.GetComponentsInChildren<Component>(true).Where(c => c && typeNames.Contains(c.GetType().Name)).ToArray())
                Object.DestroyImmediate(c);
        }

        /// <summary>
        /// XRI Starter Rig를 풀어서(Unpack) 이번 교육 조작에 맞게 정리한다.
        /// 양손 Near-Far(Grip 잡기 / Trigger 사용 / 빈손 Trigger로 UI), 왼쪽 스틱 머리 기준 이동,
        /// 오른쪽 스틱 좌우 연속 회전(느리게), 텔레포트는 연습 씬에서만 X 버튼.
        /// </summary>
        public static EduRig BuildRig(Transform parent, Vector3 pos, float yaw, bool teleport, float turnSpeed = 90f)
        {
            var rig = new EduRig();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "XR Origin (Edu)";
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            rig.root = go;

            var origin = go.GetComponent<XROrigin>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 1.36144f;
            rig.cam = origin.Camera;
            rig.cam.nearClipPlane = .02f;

            // 스타터 전용 입력 전환 관리자·상호작용 그룹은 쓰지 않는다 (입력은 아래에서 직접 지정)
            KillByName(go, "ControllerInputActionManager", "XRInteractionGroup",
                "SnapTurnProvider", "GrabMoveProvider", "TwoHandedGrabMoveProvider", "ClimbProvider", "ClimbTeleportInteractor",
                "ClimbTeleportDestinationIndicator", "JumpProvider");
            foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t && (t.name == "Poke Interactor" || t.name == "Climb" || t.name == "Jump" || t.name == "Grab Move")).ToArray())
                if (t) Object.DestroyImmediate(t.gameObject);

            var leftCtl = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "Left Controller");
            var rightCtl = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "Right Controller");
            rig.left = leftCtl.GetComponentInChildren<NearFarInteractor>(true);
            rig.right = rightCtl.GetComponentInChildren<NearFarInteractor>(true);
            foreach (var nf in new[] { rig.left, rig.right })
            {
                nf.enableUIInteraction = true;
                nf.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.StateChange;
            }
            // 손 식별 + 가까운 물건만 잡기
            var lh = leftCtl.gameObject.AddComponent<EduHand>(); lh.side = EduHand.Side.Left; lh.interactor = rig.left;
            var rh = rightCtl.gameObject.AddComponent<EduHand>(); rh.side = EduHand.Side.Right; rh.interactor = rig.right;

            // 텔레포트 레이: 왼손만, X(Primary) 누르는 동안만 켠다. 스틱 앞으로 밀기 텔레포트는 끈다.
            var rightTp = rightCtl.Find("Teleport Interactor");
            if (rightTp) Object.DestroyImmediate(rightTp.gameObject);
            var leftTp = leftCtl.Find("Teleport Interactor");
            rig.teleportRay = leftTp ? leftTp.GetComponent<XRRayInteractor>() : null;
            if (rig.teleportRay)
            {
                rig.teleportRay.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.Unused;
                rig.teleportRay.activateInput.inputSourceMode = XRInputButtonReader.InputSourceMode.Unused;
                rig.teleportRay.enableUIInteraction = false;
                // 열차 안 천장에 포물선이 막히지 않도록 직선 레이 (최대 15m)
                rig.teleportRay.lineType = XRRayInteractor.LineType.StraightLine;
                rig.teleportRay.maxRaycastDistance = 15f;
                rig.teleportRay.raycastTriggerInteraction = QueryTriggerInteraction.Ignore;
                if (!teleport) { Object.DestroyImmediate(leftTp.gameObject); rig.teleportRay = null; }
            }

            // 회전: 오른쪽 스틱 좌우만, 연속, 느리게 (Inspector에서 turnSpeed 조절)
            var turn = go.GetComponentInChildren<ContinuousTurnProvider>(true);
            turn.turnSpeed = turnSpeed;
            turn.enableTurnLeftRight = true;
            turn.enableTurnAround = false;
            turn.leftHandTurnInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
            // 오른쪽 스틱 위·아래: 시야 위·아래 (사용자 요청), 스틱 누르면 수평 복귀
            var pitch = go.AddComponent<EduPitch>(); pitch.turn = turn; pitch.yawSpeed = 60f; pitch.speed = 45f; turn.enabled = false; // 오른쪽 스틱 = 자유 시야 (EduPitch)
            go.AddComponent<EduPosture>(); // A 점프, B 앉기
            // 물건을 든 채 스틱 앞뒤로 물건이 멀어지거나 다가오는 XRI 기본 조작을 끈다 (스틱은 물건 돌리기에 씀)
            foreach (var ac in go.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Attachment.InteractionAttachController>(true))
            {
                ac.useManipulationInput = false;
                ac.manipulationInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
            }
            go.AddComponent<EduInputProbe>(); // 실기기 점검 기록 (Editor.log)
            // 이동: 왼쪽 스틱, 머리 기준
            var move = go.GetComponentInChildren<ContinuousMoveProvider>(true);
            move.moveSpeed = 1.6f;
            move.enableStrafe = true;
            move.enableFly = false;
            move.rightHandMoveInput.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
            rig.move = move;
            rig.teleportProvider = go.GetComponentInChildren<TeleportationProvider>(true);

            if (teleport && rig.teleportRay)
            {
                rig.teleport = go.AddComponent<EduTeleport>();
                rig.teleport.teleportRay = rig.teleportRay;
                rig.teleport.provider = rig.teleportProvider;
                rig.teleport.moveProvider = move;
            }

            // 머리 위치 표시(구역 판정용)
            var head = rig.cam.gameObject;
            var sc = head.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = .12f;
            var rb = head.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            head.AddComponent<EduHeadMarker>();

            rig.vision = BuildMaskVision(rig.cam.transform);
            return rig;
        }

        /// <summary>마스크 착용 시 시야 가장자리에만 보이는 얇은 후드·창 테두리 (가운데 HUD와 겹치지 않음).</summary>
        static EduMaskVision BuildMaskVision(Transform cam)
        {
            var g = new GameObject("MaskVision");
            g.transform.SetParent(cam, false);
            var vision = g.AddComponent<EduMaskVision>();
            // 마스크 시야: 둥근 창 마스크의 세로 시야(창 높이 ±.098)보다 조금 더 좁게 위·아래만 가림. 양옆은 뚫림, 색 변화 없음.
            // 기준: 헤드셋 세로 시야 약 96° → z 에서 화면 끝 높이 ≈ z × 1.11
            const float z = .21f, top = .048f, bottom = -.048f, gasket = .012f; // 요청에 따라 단계적으로 좁힘 (±.085 → ±.068 → ±.048)
            var hoodMat = EduSceneBuilder.UnlitLamp("MaskVision_Hood_Opaque", new Color(.16f, .16f, .17f));
            var gasketMat = EduSceneBuilder.UnlitLamp("MaskVision_Gasket_Opaque", new Color(.03f, .03f, .03f));
            var frame = new GameObject("Frame").transform; frame.SetParent(g.transform, false);
            EduMeshKit.Part(frame, "HoodTop", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, top + gasket + .2f, z + .001f), new Vector3(2f, .4f, .001f)), "MaskVision_HoodTop"), hoodMat);
            EduMeshKit.Part(frame, "HoodBottom", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, bottom - gasket - .2f, z + .001f), new Vector3(2f, .4f, .001f)), "MaskVision_HoodBottom"), hoodMat);
            EduMeshKit.Part(frame, "GasketTop", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, top + gasket / 2, z), new Vector3(2f, gasket, .001f)), "MaskVision_GasketTop"), gasketMat);
            EduMeshKit.Part(frame, "GasketBottom", EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, bottom - gasket / 2, z), new Vector3(2f, gasket, .001f)), "MaskVision_GasketBottom"), gasketMat);            // 시야 아래쪽 안내 문구
            var tg = new GameObject("MaskNotice", typeof(RectTransform)); tg.transform.SetParent(frame, false);
            tg.transform.localPosition = new Vector3(-.05f, (bottom + .012f) * .7f, .147f); // 아래 가림 띠 바로 위, 보이는 영역 안
            var tmp = tg.AddComponent<TMPro.TextMeshPro>();
            tmp.font = EduFont.Get(); tmp.text = "마스크 착용중 (시야제한)";
            tmp.rectTransform.sizeDelta = new Vector2(.18f, .018f);
            tmp.enableAutoSizing = true; tmp.fontSizeMin = .05f; tmp.fontSizeMax = 2f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center; tmp.color = new Color(.92f, .92f, .9f, .95f);
            tmp.enableWordWrapping = false;
            tmp.outlineWidth = .25f; tmp.outlineColor = new Color32(0, 0, 0, 200); // 장면 위에서도 읽히게
            vision.frame = frame.gameObject;
            frame.gameObject.SetActive(false);
            return vision;
        }

        // 둥근 사각 고리: 안쪽 (a,b,r) 곡선에서 바깥으로 width 만큼. 바깥쪽 모서리 반지름은 r + width + extraR
        static Mesh RoundRing(float a, float b, float r, float width, float extraR, float zIn, float zOut)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            const int K = 10;
            var cs = new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };
            int n = 0;
            for (int q = 0; q < 4; q++)
                for (int k = 0; k <= K; k++)
                {
                    float ang = (q * 90 + 90f * k / K) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    var ci = new Vector2(cs[q].x * (a - r), cs[q].y * (b - r));
                    float R = r + width + extraR, A = a + width, B = b + width;
                    var co = new Vector2(cs[q].x * (A - R), cs[q].y * (B - R));
                    v.Add(new Vector3(ci.x + d.x * r, ci.y + d.y * r, zIn));
                    v.Add(new Vector3(co.x + d.x * R, co.y + d.y * R, zOut));
                    n++;
                }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; int i0 = i * 2, i1 = i * 2 + 1, j0 = j * 2, j1 = j * 2 + 1;
                t.AddRange(new[] { i0, j0, j1, i0, j1, i1 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------------- HUD ----------------
        static Material HudOverlayMaterial()
        {
            string path = EduMeshKit.MatDir + "Edu_HUD_Overlay.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("SubwayEdu/HudOverlay");
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            EditorUtility.SetDirty(m);
            return m;
        }

        static TMPro.TextMeshProUGUI MakeText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, Color color, Color? back, FontStyle style = FontStyle.Normal, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Transform host = parent;
            if (back.HasValue)
            {
                var bg = new GameObject(name + "_Back", typeof(RectTransform), typeof(Image));
                bg.transform.SetParent(parent, false);
                var r = bg.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = size;
                bg.GetComponent<Image>().color = back.Value;
                host = bg.transform; pos = Vector2.zero;
            }
            var g = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            g.transform.SetParent(host, false);
            var rt = g.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = size - new Vector2(24, 8);
            var t = g.GetComponent<TMPro.TextMeshProUGUI>();
            t.font = EduFont.Get(); t.fontSharedMaterial = EduFont.Overlay(); // Noto Sans KR SDF (한글 선명)
            t.fontSize = fontSize; t.color = color; t.alignment = Align(anchor);
            t.fontStyle = style == FontStyle.Bold ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal;
            t.textWrappingMode = TMPro.TextWrappingModes.Normal; t.overflowMode = TMPro.TextOverflowModes.Overflow;
            t.richText = true; t.raycastTarget = false; t.text = "";
            // 글이 길면 칸 안에 들어가도록 글자 크기를 자동으로 줄인다 (창 밖으로 넘치지 않게)
            t.enableAutoSizing = true; t.fontSizeMax = fontSize; t.fontSizeMin = Mathf.Round(fontSize * .55f);
            t.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            return t;
        }

        public static TMPro.TextAlignmentOptions Align(TextAnchor a) => a switch
        {
            TextAnchor.UpperLeft => TMPro.TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TMPro.TextAlignmentOptions.Top,
            TextAnchor.MiddleLeft => TMPro.TextAlignmentOptions.Left,
            _ => TMPro.TextAlignmentOptions.Center,
        };

        public static Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, UnityAction action)
        {
            var g = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            g.transform.SetParent(parent, false);
            var r = g.GetComponent<RectTransform>(); r.anchoredPosition = pos; r.sizeDelta = size;
            g.GetComponent<Image>().color = new Color(.16f, .42f, .78f, .95f);
            var b = g.GetComponent<Button>();
            var cb = b.colors; cb.highlightedColor = new Color(.55f, .8f, 1f); cb.pressedColor = new Color(.3f, .9f, .5f); cb.disabledColor = new Color(.35f, .35f, .35f, .7f); b.colors = cb;
            var t = MakeText(g.transform, "Label", Vector2.zero, size, 26, Color.white, null, FontStyle.Bold);
            t.text = label;
            UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }

        public class Hud { public EduGuide guide; public Transform checklistPanel; public Transform resultPanel; public EduSceneLoader loader; }

        public static Hud BuildHud(Transform parent, Camera cam)
        {
            var hud = new Hud();
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
            es.transform.SetParent(parent, false);

            var canvasGo = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvas.sortingOrder = 10;
            canvasGo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3; // 크게 올리면 한글 글꼴 텍스처(4096)가 넘쳐 글자가 깨짐
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(900, 640);
            rt.localScale = Vector3.one * .00135f; // 글자 35% 크게
            canvasGo.transform.position = cam.transform.position + cam.transform.forward * 1.6f;

            var guide = canvasGo.AddComponent<EduGuide>();
            guide.head = cam.transform;
            guide.followRoot = canvasGo.transform;
            var dark = new Color(0, 0, 0, .62f);
            guide.situationText = MakeText(canvasGo.transform, "Situation", new Vector2(0, 262), new Vector2(860, 118), 26, new Color(.85f, .88f, .92f), dark);
            guide.objectiveText = MakeText(canvasGo.transform, "Objective", new Vector2(0, 140), new Vector2(860, 118), 32, new Color(1f, .9f, .35f), new Color(0, 0, 0, .72f), FontStyle.Bold);
            guide.hintText = MakeText(canvasGo.transform, "Hint", new Vector2(0, 44), new Vector2(760, 64), 26, new Color(.55f, .95f, 1f), dark);
            guide.toastText = MakeText(canvasGo.transform, "Toast", new Vector2(0, -40), new Vector2(820, 90), 26, Color.white, new Color(.45f, .22f, .02f, .82f));
            guide.subtitleText = MakeText(canvasGo.transform, "Subtitle", new Vector2(0, -250), new Vector2(860, 84), 26, Color.white, new Color(0, 0, 0, .78f));
            var audio = canvasGo.AddComponent<AudioSource>(); audio.playOnAwake = false; audio.spatialBlend = 0;
            guide.uiAudio = audio;

            // 체크리스트 (연습) - 왼쪽에 비스듬히
            var cl = new GameObject("ChecklistPanel", typeof(RectTransform), typeof(Image));
            cl.transform.SetParent(canvasGo.transform, false);
            var clr = cl.GetComponent<RectTransform>(); clr.sizeDelta = new Vector2(400, 560);
            cl.transform.localPosition = new Vector3(-700, 20, -120);
            cl.transform.localRotation = Quaternion.Euler(0, -28, 0);
            cl.GetComponent<Image>().color = new Color(0, .05f, .12f, .78f);
            guide.checklistText = MakeText(cl.transform, "ChecklistText", new Vector2(0, 46), new Vector2(390, 440), 26, Color.white, null, FontStyle.Normal, TextAnchor.UpperLeft);
            guide.checklistPanel = cl;
            cl.SetActive(false);
            hud.checklistPanel = cl.transform;

            // 결과 화면
            var res = new GameObject("ResultPanel", typeof(RectTransform), typeof(Image));
            res.transform.SetParent(canvasGo.transform, false);
            res.GetComponent<RectTransform>().sizeDelta = new Vector2(880, 600);
            res.transform.localPosition = new Vector3(0, 0, -20);
            res.GetComponent<Image>().color = new Color(.02f, .06f, .1f, .95f);
            guide.resultTitle = MakeText(res.transform, "ResultTitle", new Vector2(0, 250), new Vector2(840, 70), 32, new Color(.5f, 1f, .6f), null, FontStyle.Bold);
            guide.resultBody = MakeText(res.transform, "ResultBody", new Vector2(0, 30), new Vector2(840, 360), 26, Color.white, null, FontStyle.Normal, TextAnchor.UpperLeft);
            guide.resultPanel = res;
            hud.resultPanel = res.transform;

            hud.loader = canvasGo.AddComponent<EduSceneLoader>();
            hud.guide = guide;
            // 안내 HUD는 벽·문·기둥에 가려지지 않게 항상 위에 그린다 (깊이 비교 끔)
            var overlay = HudOverlayMaterial();
            foreach (var gr in canvasGo.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) if (!(gr is TMPro.TMP_Text)) gr.material = overlay;
            return hud;
        }
    }
}
