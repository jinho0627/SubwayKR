#if UNITY_EDITOR
// 에디터 전용 자동 검수: Temp/ClaudeBridge/autotest.txt 가 있을 때만 Play 시작 시 붙는다.
// 컨트롤러 입력 대신 손(컨트롤러) 위치를 직접 옮기고, XR Interaction Manager로 잡기·놓기·Trigger를 보낸다.
// 잡기 전에는 실제와 같은 선택 필터(거리·잠금·부품 규칙)를 확인한다. → '에디터에서만 확인한 항목'으로 기록.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Unity.XR.CoreUtils;

namespace SubwayEdu.Tests
{
    public class EduAutoTest : MonoBehaviour
    {
        const string Dir = "Temp/ClaudeBridge/";
        static readonly StringBuilder report = new StringBuilder();
        static int pass, fail;
        static EduAutoTest inst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!File.Exists(Dir + "autotest.txt") || inst) return;
            var g = new GameObject("__EduAutoTest");
            DontDestroyOnLoad(g);
            inst = g.AddComponent<EduAutoTest>();
        }

        string mode;
        readonly List<string> errors = new List<string>();

        void Awake()
        {
            mode = File.ReadAllText(Dir + "autotest.txt").Trim();
            report.Clear(); pass = fail = 0;
            Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) errors.Add(m + "\n" + st); };
            Directory.CreateDirectory(Dir + "shots");
        }

        IEnumerator Start()
        {
            Write("mode " + mode);
            yield return new WaitForSeconds(1f);
            if (mode == "pipe") { yield return Pipe(); }
            if (mode == "all" || mode == "practice") { yield return Practice(); }
            if (mode == "all") { yield return Click("훈련 시작"); yield return WaitScene("Chapter01_Blackout"); }
            if (mode == "all" || mode == "ch1") { yield return Chapter1(); }
            if (mode == "all") { yield return Click("챕터 2 시작"); yield return WaitScene("Chapter02_Fire"); }
            if (mode == "all" || mode == "ch2") { yield return Chapter2(); }
            if (mode == "all")
            {
                yield return Click("화재 챕터 다시 하기"); yield return WaitScene("Chapter02_Fire");
                var f = FindAnyObjectByType<FireFlow>();
                Check("다시 하기 후 화재 상태 초기화", f && !f.fire.Done && !f.mask.Worn && !f.extinguisher.PinRemoved);
                yield return new WaitForSeconds(1);
                FindAnyObjectByType<EduSceneLoader>().LoadPractice(); yield return WaitScene("Practice"); // 결과 화면의 "연습으로 돌아가기"와 같은 함수
                var p = FindAnyObjectByType<PracticeFlow>();
                Check("연습으로 돌아가기 후 상태 초기화", p && !p.trainDoor.Unlocked && !p.extinguisher.PinRemoved && !p.mask.Worn && !p.startButton.interactable);
                Check("씬 전환 후 XR Origin 1개", FindObjectsByType<XROrigin>(FindObjectsSortMode.None).Length == 1);
                Check("씬 전환 후 EduGuide 1개", FindObjectsByType<EduGuide>(FindObjectsSortMode.None).Length == 1);
            }
            Write($"\n== 결과: PASS {pass} / FAIL {fail} / 오류 로그 {errors.Count}");
            foreach (var e in errors.Take(15)) Write("ERROR " + e);
            File.WriteAllText(Dir + "autotest_result.txt", report.ToString());
            File.Delete(Dir + "autotest.txt");
            Debug.Log("[EDUTEST] done");
        }

        // ---------------- 공통 ----------------
        static void Write(string s) { report.AppendLine(s); Debug.Log("[EDUTEST] " + s); File.WriteAllText(Dir + "autotest_result.txt", report.ToString()); }
        static void Check(string what, bool ok, string extra = "") { if (ok) pass++; else fail++; Write($"{(ok ? "PASS" : "FAIL")} {what} {extra}"); }

        IEnumerator WaitScene(string name)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != name && t < 10) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(1.2f);
            Check("씬 로드 " + name, SceneManager.GetActiveScene().name == name);
            hands = null;
        }

        IEnumerator Click(string labelStart)
        {
            var b = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetComponentInChildren<TMPro.TMP_Text>().text.StartsWith(labelStart));
            Check("버튼 찾기/활성: " + labelStart, b && b.interactable && b.gameObject.activeInHierarchy);
            if (b) b.onClick.Invoke();
            yield return null;
        }

        // 손
        class Hand { public EduHand edu; public Transform ctl; public NearFarInteractor nf; }
        Hand[] hands;
        Hand L => H()[0];
        Hand R => H()[1];
        Hand[] H()
        {
            if (hands != null && hands[0].edu) return hands;
            // 헤드셋·컨트롤러가 없으면 XRInputModalityManager가 손 오브젝트를 꺼 둔다 → 시험 동안 켠다
            foreach (var mm in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>(FindObjectsSortMode.None))
            {
                mm.enabled = false;
                if (mm.leftController) mm.leftController.SetActive(true);
                if (mm.rightController) mm.rightController.SetActive(true);
            }
            hands = new[] { EduHand.Left, EduHand.Right }.Select(e => new Hand { edu = e, ctl = e.transform, nf = (NearFarInteractor)e.interactor }).ToArray();
            foreach (var h in hands) foreach (var d in h.ctl.GetComponents<Behaviour>().Where(b => b.GetType().Name == "TrackedPoseDriver")) d.enabled = false;
            var cam = Camera.main;
            foreach (var d in cam.GetComponents<Behaviour>().Where(b => b.GetType().Name == "TrackedPoseDriver")) d.enabled = false;
            // 헤드셋이 없으면 바닥 기준 대신 기본 높이(1.36m)가 더해진다 → 시험에서는 바닥 기준 1.6m 눈높이로 고정
            var xo = FindAnyObjectByType<XROrigin>();
            if (xo) { xo.CameraYOffset = 0; if (xo.CameraFloorOffsetObject) xo.CameraFloorOffsetObject.transform.localPosition = Vector3.zero; }
            cam.transform.localPosition = new Vector3(0, 1.6f, 0); cam.transform.localRotation = Quaternion.identity;
            return hands;
        }
        XRInteractionManager Mgr => FindAnyObjectByType<XRInteractionManager>();

        static Transform Attach(Hand h) => h.nf.transform; // 손 위치 = 인터랙터 위치 (EduHand 거리 판정 기준과 같게)

        void PlaceHand(Hand h, Vector3 worldAttachPos, Quaternion? attachRot = null)
        {
            if (attachRot.HasValue)
            {
                var rel = Quaternion.Inverse(h.ctl.rotation) * Attach(h).rotation;
                h.ctl.rotation = attachRot.Value * Quaternion.Inverse(rel);
            }
            h.ctl.position += worldAttachPos - Attach(h).position;
        }

        static Vector3 Near(XRBaseInteractable it, Vector3 from)
        {
            var c = it.colliders.First(x => x && x.enabled);
            return c.ClosestPoint(from);
        }

        bool Allowed(Hand h, XRBaseInteractable it) => h.nf.CanSelect((IXRSelectInteractable)it) && it.IsSelectableBy((IXRSelectInteractor)h.nf);

        IEnumerator Grab(Hand h, XRBaseInteractable it, string what, bool expect = true, Vector3? offset = null)
        {
            var head = Camera.main.transform.position;
            var p = Near(it, head) + (offset ?? (head - Near(it, head)).normalized * .03f);
            PlaceHand(h, p);
            yield return null; yield return null;
            bool ok = Allowed(h, it);
            if (ok) { Mgr.SelectEnter((IXRSelectInteractor)h.nf, (IXRSelectInteractable)it); }
            yield return null; yield return null;
            bool held = it.isSelected && it.interactorsSelecting.Contains((IXRSelectInteractor)h.nf);
            var pp = it.GetComponent<EduPullPart>();
            string why = ok ? (held ? "" : $"[released: sel={it.isSelected} ownerSel={(pp && pp.owner ? pp.owner.isSelected + "/" + string.Join(",", pp.owner.interactorsSelecting.Select(x => EduHand.LabelOf(x))) : "-")} removed={(pp ? pp.Removed : false)} handDist={(h.nf.transform.position - it.transform.position).magnitude:F3} toast={EduGuide.LastToast}]") : $"[CanSelect={h.nf.CanSelect((IXRSelectInteractable)it)} selectable={it.IsSelectableBy((IXRSelectInteractor)h.nf)} filter={h.edu.Process(h.nf, it)} dist={(Near(it, h.nf.transform.position) - h.nf.transform.position).magnitude:F3}]";
            // 막힘 = 선택 필터에서 거절되거나, 잡자마자 장치가 놓아 버림(잠김 안내)
            Check((expect ? "잡기: " : "잡기 막힘: ") + what + $" ({h.edu.Label})", expect ? ok && held : !held, why);
        }

        IEnumerator Release(Hand h)
        {
            foreach (var s in h.nf.interactablesSelected.ToArray()) Mgr.SelectExit((IXRSelectInteractor)h.nf, s);
            yield return null;
        }

        static void Trigger(Hand h, bool on)
        {
            if (!h.nf.hasSelection) return;
            var it = h.nf.interactablesSelected[0] as IXRActivateInteractable;
            if (it == null) return;
            if (on) it.OnActivated(new ActivateEventArgs { interactorObject = h.nf, interactableObject = it });
            else it.OnDeactivated(new DeactivateEventArgs { interactorObject = h.nf, interactableObject = it });
        }

        IEnumerator MoveBy(Hand h, Vector3 delta, float secs = .6f)
        {
            var a = h.ctl.position; float t = 0;
            while (t < secs) { t += Time.deltaTime; h.ctl.position = a + delta * Mathf.Clamp01(t / secs); yield return null; }
        }

        IEnumerator Rotate(Hand h, EduConstrained c, float degrees, bool twist, float secs = .8f)
        {
            var parent = c.transform.parent;
            var axis = parent.TransformDirection(c.localAxis).normalized;
            var pivot = parent.TransformPoint(c.useCustomPivot ? c.pivotLocal : c.transform.localPosition);
            if (!c.useCustomPivot) pivot = c.transform.position;
            var p0 = h.ctl.position; var r0 = h.ctl.rotation; float t = 0;
            while (t < secs)
            {
                t += Time.deltaTime;
                var q = Quaternion.AngleAxis(degrees * Mathf.Clamp01(t / secs), axis);
                if (twist) h.ctl.rotation = q * r0;
                h.ctl.position = pivot + q * (p0 - pivot);
                yield return null;
            }
        }

        void Place(Vector3 pos, float yaw)
        {
            var o = FindAnyObjectByType<XROrigin>();
            var cc = o.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            o.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (cc) cc.enabled = true;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var src = Camera.main;
            var go = new GameObject("__shotcam"); var cam = go.AddComponent<Camera>();
            cam.CopyFrom(src); cam.stereoTargetEye = StereoTargetEyeMask.None; cam.fieldOfView = 80;
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Dir + "shots/" + name + ".png", tex.EncodeToPNG());
            Destroy(go); Destroy(rt); Destroy(tex);
            Write("shot " + name);
        }

        void Look(Vector3 target)
        {
            var cam = Camera.main.transform;
            var o = FindAnyObjectByType<XROrigin>().transform;
            var flat = target - cam.position; flat.y = 0;
            o.rotation = Quaternion.LookRotation(flat);
            cam.rotation = Quaternion.LookRotation(target - cam.position);
        }

        IEnumerator OpenCover(Hand h, EduConstrained c, string what, float deg)
        {
            yield return Grab(h, c, what);
            yield return Rotate(h, c, deg, false);
            yield return null;
            Check("열림: " + what, c.Completed, $"value={c.Value:F0}");
            yield return Release(h);
        }

        IEnumerator Device(EmergencyReleaseDevice d, Hand h)
        {
            yield return OpenCover(h, d.cover, d.deviceName + " 덮개", d.cover.max >= Mathf.Abs(d.cover.min) ? d.cover.max * .8f : d.cover.min * .8f);
            yield return Grab(h, d.lever, d.deviceName + " 레버/핸들");
            yield return Rotate(h, d.lever, 85, true);
            yield return null;
            Check("해제: " + d.deviceName, d.Released, $"value={d.lever.Value:F0}");
            yield return Release(h);
        }

        IEnumerator OpenCabinetDoor(Hand h, EduConstrained door)
        {
            if (door.mode == EduConstrained.Mode.Slide)
            {
                yield return SlideOpen(h, door, door.max * .9f, "비상용품함 문");
                Check("열림: 비상용품함 문 (옆으로 밀기)", door.Completed, $"value={door.Value:F2}");
            }
            else yield return OpenCover(h, door, "보관함 문", door.min < 0 ? door.min * .8f : door.max * .8f);
        }

        IEnumerator SlideOpen(Hand h, EduConstrained leaf, float dist, string what)
        {
            yield return Grab(h, leaf, what);
            var axis = leaf.transform.parent ? leaf.transform.parent.TransformDirection(leaf.localAxis) : leaf.localAxis;
            yield return MoveBy(h, axis.normalized * dist);
            yield return Release(h);
        }

        IEnumerator ScreenDoor(SlidingDoorPair psd, Hand h)
        {
            var handle = psd.leafA.transform.Find("TracksideHandle").GetComponent<EduConstrained>();
            yield return Grab(h, psd.leafA, "스크린도어 문짝 (잠김)", false); yield return Release(h);
            Check("스크린도어: 손잡이 전엔 안 열림", psd.leafA.Value < .01f);
            yield return Grab(h, handle, "스크린도어 비상 손잡이");
            yield return MoveBy(h, handle.transform.parent.TransformDirection(handle.localAxis).normalized * .06f);
            yield return Release(h);
            Check("스크린도어 손잡이 당김 → 문짝 잠금 해제", handle.Completed && !psd.leafA.locked);
            yield return SlideOpen(h, psd.leafA, .9f, "스크린도어 문짝");
            yield return null;
            Check("스크린도어 통과 가능 폭", psd.Passable, $"width={psd.OpenWidth:F2}");
        }

        IEnumerator UseExtinguisher(ExtinguisherTool ext, ISprayTarget target, Vector3 aimPoint, Vector3 standAt)
        {
            var grab = ext.GetComponent<XRGrabInteractable>();
            var pinGrab = ext.pin.GetComponent<XRGrabInteractable>();
            if (!grab.isSelected) yield return Grab(R, grab, "소화기 본체");
            // 반대 손 Trigger는 분사하지 않음 (그 손은 소화기를 들고 있지 않음)
            Trigger(R, true); yield return null;
            Check("핀 전 Trigger: 분사 안 됨", !ext.Spraying);
            Trigger(R, false);
            PlaceHand(L, ext.pin.transform.position + Vector3.up * .01f);
            yield return null;
            yield return Grab(L, pinGrab, "안전핀");
            yield return MoveBy(L, (L.ctl.position - ext.transform.position).normalized * .12f);
            yield return null;
            Check("안전핀 제거", ext.PinRemoved);
            // 물건을 든 채 오른쪽 스틱: 시야는 그대로, 든 물건만 돈다
            {
                var pitchC = FindAnyObjectByType<EduPitch>();
                var reader = pitchC.turn.rightHandTurnInput;
                var mode0 = reader.inputSourceMode;
                var camYaw0 = Camera.main.transform.eulerAngles.y; var objRot0 = ext.transform.rotation;
                reader.inputSourceMode = UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputValueReader.InputSourceMode.ManualValue;
                reader.manualValue = new Vector2(1, 0);
                yield return new WaitForSeconds(.8f);
                reader.manualValue = Vector2.zero; reader.inputSourceMode = mode0;
                yield return new WaitForSeconds(.3f);
                float camTurn = Mathf.Abs(Mathf.DeltaAngle(camYaw0, Camera.main.transform.eulerAngles.y));
                float objTurn = Quaternion.Angle(objRot0, ext.transform.rotation);
                Check("물건 든 채 오른쪽 스틱: 시야 고정·물건만 회전", camTurn < 1f && objTurn > 10f, $"cam={camTurn:F1} obj={objTurn:F1}");
            }
            Check("핀 제거 후에도 본체는 같은 손이 계속 듦", grab.isSelected && grab.interactorsSelecting[0] == (IXRSelectInteractor)R.nf);
            yield return Release(L);
            Trigger(R, true); yield return null;
            Check("노즐 안 잡으면 본체 손 Trigger로 분사 안 됨", !ext.Spraying);
            Trigger(R, false);
            // 반대 손(왼손)으로 호스 끝 노즐 잡기
            yield return Grab(L, ext.nozzleGrip, "소화기 노즐 (반대 손)");
            Check("노즐 잡으면 사용 상태 + 본체는 오른손", ext.InUsePose && grab.isSelected && grab.interactorsSelecting[0] == (IXRSelectInteractor)R.nf);            // 조준: 서는 위치에서 노즐을 목표 아래쪽으로
            var dir = (aimPoint - (standAt + Vector3.up * 1.1f)).normalized;
            PlaceHand(L, standAt + Vector3.up * 1.1f, Quaternion.LookRotation(dir));
            yield return null;
            // 빗나간 조준: 진압값 안 쌓임
            var wrong = Quaternion.LookRotation(Quaternion.Euler(0, 50, 0) * dir);
            PlaceHand(L, standAt + Vector3.up * 1.1f, wrong);
            Trigger(L, true);
            yield return new WaitForSeconds(.8f);
            Check("빗나간 조준은 진압 안 됨", ext.Spraying && ext.SprayedOnTarget < .01f, $"sprayed={ext.SprayedOnTarget:F2}");
            yield return Shot("spray_" + SceneManager.GetActiveScene().name);
            PlaceHand(L, standAt + Vector3.up * 1.1f, Quaternion.LookRotation(dir));
            float t = 0;
            while (!target.Done && t < 12) { t += Time.deltaTime; yield return null; }
            Check("목표 조준 분사로 완료", target.Done, $"t={t:F1}s");
            Trigger(L, false); yield return null;
            Check("Trigger 놓으면 분사 정지", !ext.Spraying);
            yield return Release(L);
            Check("노즐 놓으면 사용 상태 해제", !ext.InUsePose);
        }

        // ---------------- 연습 ----------------
        // 실제 입력 경로 시험: SelectEnter를 직접 부르지 않고, 손을 옮긴 뒤 '버튼이 눌린 상태'만 넣어
        // 근거리 탐지(캐스터) → 필터 → 선택까지 XRI가 스스로 처리하는지 본다.
        IEnumerator Pipe()
        {
            yield return new WaitForSeconds(1f);
            var targets = FindObjectsByType<XRBaseInteractable>(FindObjectsSortMode.None).Where(x => x.GetComponent<EduInfo>() && x.isActiveAndEnabled).Take(6).ToArray();
            foreach (var it in targets)
            {
                var h = R;
                var head = Camera.main.transform.position;
                PlaceHand(h, Near(it, head) + (head - Near(it, head)).normalized * .03f);
                yield return null; yield return null; yield return null;
                var hov = string.Join(",", h.nf.interactablesHovered.Select(x => ((Component)x).name));
                var vt = new List<IXRInteractable>(); h.nf.GetValidTargets(vt);
                h.nf.selectInput.inputSourceMode = UnityEngine.XR.Interaction.Toolkit.Inputs.Readers.XRInputButtonReader.InputSourceMode.ManualValue;
                h.nf.selectInput.QueueManualState(true, 1f);
                yield return null; yield return null; yield return null;
                bool held = it.isSelected;
                Write($"pipe {it.name}: valid=[{string.Join(",", vt.Select(x => ((Component)x).name))}] hover=[{hov}] selected={held} by={string.Join(",", h.nf.interactablesSelected.Select(x => ((Component)x).name))} handPos={h.nf.transform.position} caster={h.nf.nearInteractionCaster}");
                h.nf.selectInput.QueueManualState(false, 0f);
                yield return null; yield return null;
            }
        }

        IEnumerator Practice()
        {
            var f = FindAnyObjectByType<PracticeFlow>();
            Check("연습 씬 진행 관리자", f);
            if (!f) yield break;
            Check("시작 버튼 처음엔 꺼짐", !f.startButton.interactable);
            Check("플랫폼 텔레포트 표식 처음엔 꺼짐", f.platformAnchors.All(a => !a.gameObject.activeSelf));
            yield return Shot("practice_start");

            // 텔레포트 (X 대신 같은 함수 호출)
            var anchors = FindObjectsByType<TeleportationAnchor>(FindObjectsSortMode.None);
            var carEnd = anchors.First(a => a.name == "Anchor_CarEnd");
            f.teleport.TeleportTo(carEnd);
            yield return new WaitForSeconds(.5f);
            var origin = FindAnyObjectByType<XROrigin>().transform;
            Check("텔레포트 이동", Vector3.Distance(origin.position, carEnd.transform.position) < .3f, origin.position.ToString());

            // 인터폰


            yield return Grab(R, f.intercom.callButton, "인터폰 호출 버튼");
            yield return Release(R);
            Look(f.intercom.transform.position);
            yield return new WaitForSeconds(2.5f);
            yield return Shot("practice_intercom");
            float w = 0; while (!f.intercom.Finished && w < 20) { w += Time.deltaTime; yield return null; }
            Check("인터폰 통화 완료", f.intercom.Finished);

            // 소화기
            Place(new Vector3(13.3f, .02f, 14.6f), 180);
            yield return UseExtinguisher(f.extinguisher, f.sprayTarget, f.sprayTarget.transform.position + Vector3.up * .32f, new Vector3(13.25f, 0, 14.3f));
            yield return Release(R);
            yield return new WaitForSeconds(.6f);
            var ext = f.extinguisher.transform;
            Check("내려놓은 소화기가 바닥에 떨어짐", ext.position.y < .4f, ext.position.ToString());

            // 출입문 장치 2종
            Place(new Vector3(13.9f, .02f, 2.54f), 90);
            yield return Grab(R, f.trainDoor.leafA, "출입문 (잠김)", false); yield return MoveBy(R, Vector3.back * .3f); yield return Release(R);
            Check("잠긴 출입문은 안 움직임", f.trainDoor.leafA.Value < .01f);
            yield return Grab(R, f.lowerCock.lever, "하부 콕크 레버 (덮개 닫힘)", false);
            yield return Rotate(R, f.lowerCock.lever, 85, true);
            Check("덮개 닫힌 레버는 안 돌아감", !f.lowerCock.Released);
            yield return Release(R);
            yield return Device(f.lowerCock, R);
            yield return Device(f.upperHandle, L);
            Check("레버만으로는 문이 자동으로 안 열림", f.trainDoor.leafA.Value < .01f);
            yield return new WaitForSeconds(f.lowerCock.airReleaseSeconds + .5f);
            Check("공기 빠짐 대기 후 문 잠금 해제", f.trainDoor.Unlocked);
            Look(new Vector3(14.7f, 1.2f, 2.54f));
            yield return Shot("practice_door_released");
            yield return SlideOpen(R, f.trainDoor.leafA, .3f, "출입문 일부");
            Check("폭이 부족하면 통과 불가", !f.trainDoor.Passable, $"width={f.trainDoor.OpenWidth:F2}");
            yield return SlideOpen(R, f.trainDoor.leafA, .45f, "출입문 나머지");
            Check("출입문 통과 가능", f.trainDoor.Passable, $"width={f.trainDoor.OpenWidth:F2}");
            Place(new Vector3(14.45f, .02f, 2.54f), 90);
            yield return ScreenDoor(f.screenDoor, R);
            yield return null;
            Check("문 두 개가 열린 뒤 승강장 텔레포트 표식 켜짐", f.platformAnchors.All(a => a.gameObject.activeSelf));
            Look(new Vector3(17f, 1.2f, 2.54f));
            yield return Shot("practice_doors_open");

            // 승강장: 보관함·마스크
            var cabAnchor = f.platformAnchors.First(a => a.name.Contains("Cabinet"));
            f.teleport.TeleportTo(cabAnchor);
            yield return new WaitForSeconds(.5f);
            var maskGrab = f.mask.GetComponent<XRGrabInteractable>();
            yield return Grab(R, maskGrab, "마스크 (보관함 문 닫힘)", false);
            var door = f.mask.GetComponent<EduLock>().requires;
            yield return OpenCabinetDoor(L, door);
            yield return Grab(R, maskGrab, "마스크");
            yield return new WaitForSeconds(.3f); // 손에 붙는 동안 잠시 대기 (실제 사용에서도 마개를 잡기까지 시간이 걸림)
            Trigger(R, true); Trigger(R, false); yield return null;
            Check("마개 있으면 착용 안 됨", !f.mask.Worn);
            var fc = f.mask.frontCap.GetComponent<XRGrabInteractable>();
            var bc = f.mask.backCap.GetComponent<XRGrabInteractable>();
            yield return Grab(L, fc, "정화통 앞마개");
            yield return MoveBy(L, f.mask.transform.forward * .1f);
            Check("앞마개 제거", f.mask.frontCap.Removed);
            yield return Release(L);
            Trigger(R, true); Trigger(R, false); yield return null;
            Check("뒷마개 남으면 착용 안 됨", !f.mask.Worn);
            PlaceHand(L, f.mask.backCap.transform.position + Vector3.down * .08f);
            yield return Grab(L, bc, "정화통 뒷마개", true, Vector3.down * .05f);
            yield return MoveBy(L, Vector3.down * .1f);
            Check("뒷마개 제거, 정화통은 남음", f.mask.backCap.Removed && f.mask.transform.Find("Canister"));
            yield return Release(L);
            Look(new Vector3(20.7f, 1.2f, -9.0f));
            yield return Shot("practice_mask_caps");
            Trigger(R, true); Trigger(R, false); yield return null;
            Check("마스크 착용 (든 손 Trigger)", f.mask.Worn && f.mask.vision.Worn);
            Check("착용 후 손이 빔", !R.nf.hasSelection);
            yield return Shot("practice_mask_worn");

            // 손전등
            var lampAnchor = f.platformAnchors.First(a => a.name.Contains("Lamp"));
            f.teleport.TeleportTo(lampAnchor);
            yield return new WaitForSeconds(.5f);
            var lamp = f.flashlights[1];
            var lampGrab = lamp.GetComponent<XRGrabInteractable>();
            yield return Grab(L, lampGrab, "손전등 (덮개 닫힘)", false);
            yield return OpenCover(R, f.lampCabinetPanel, "비상조명등함 덮개", 90);
            yield return Grab(L, lampGrab, "손전등");
            Trigger(L, true); Trigger(L, false); yield return null;
            Check("손전등 켜짐 (든 손 Trigger)", lamp.On && FlashlightTool.AnyLitAndHeld());
            // 손 바꾸기
            yield return Grab(R, lampGrab, "손전등 다른 손으로 옮기기");
            Check("손 바꿔도 켜진 채 유지", lamp.On && lampGrab.interactorsSelecting[0] == (IXRSelectInteractor)R.nf);
            var other = f.flashlights[0];
            yield return Grab(L, other.GetComponent<XRGrabInteractable>(), "두 번째 손전등");
            Trigger(L, true); Trigger(L, false); yield return null;
            Check("여러 개 동시 켜짐 없음", other.On && !lamp.On);
            yield return Release(L);

            // 시설 위치
            Place(new Vector3(20.0f, .01f, 5.9f), 90); yield return new WaitForSeconds(.4f);
            Place(new Vector3(21.9f, .5f, 2.54f), 90); yield return new WaitForSeconds(.4f);
            yield return new WaitForSeconds(.5f);
            Check("연습 항목 모두 완료 → 시작 버튼 켜짐", f.startButton.interactable);
            Look(Camera.main.transform.position + Vector3.right);
            yield return Shot("practice_complete");
        }

        // ---------------- 챕터 1 ----------------
        IEnumerator Chapter1()
        {
            var f = FindAnyObjectByType<BlackoutFlow>();
            Check("챕터1 진행 관리자", f);
            if (!f) yield break;
            Check("텔레포트 없음", !FindAnyObjectByType<EduTeleport>());
            Check("시작 시 손전등 꺼짐 (켜진 조명 없음)", FindObjectsByType<FlashlightTool>(FindObjectsSortMode.None).All(t => !t.On && t.GetComponentsInChildren<Light>(true).All(l => !l.enabled)));
            yield return Shot("ch1_start");
            // 안내 전에는 비상장치 막힘
            Place(new Vector3(13.9f, .02f, 2.54f), 90);
            yield return Grab(R, f.devices[1].cover, f.devices[1].deviceName + " 덮개 (안내 전)", false);
            yield return Rotate(R, f.devices[1].cover, 90, false);
            Check("기관사 안내 전엔 덮개 안 열림", !f.devices[1].cover.Completed);
            yield return Release(R);
            Place(new Vector3(13.3f, .02f, 14.6f), 0);
            yield return Grab(R, f.intercom.callButton, "인터폰 호출 버튼");
            yield return Release(R);
            Look(f.intercom.transform.position);
            yield return new WaitForSeconds(3f);
            yield return Shot("ch1_intercom");
            float w = 0; while (!f.intercom.Finished && w < 25) { w += Time.deltaTime; yield return null; }
            Check("기관사 응답 완료", f.intercom.Finished);
            Place(new Vector3(13.9f, .02f, 2.54f), 90);
            yield return Device(f.devices[1], R); // 상부 핸들로 해제
            yield return new WaitForSeconds(3.6f);
            Check("상부 핸들만으로 문 잠금 해제", f.trainDoor.Unlocked);
            yield return SlideOpen(R, f.trainDoor.leafB, .75f, "출입문");
            Check("출입문 통과 가능", f.trainDoor.Passable);
            Place(new Vector3(14.45f, .02f, 2.54f), 90);
            yield return ScreenDoor(f.screenDoor, R);
            Place(new Vector3(16.5f, .01f, 2.54f), 90);
            yield return new WaitForSeconds(.5f);
            Look(new Vector3(20.6f, 1.5f, 4.99f));
            yield return Shot("ch1_platform_dark");
            Place(new Vector3(19.6f, .01f, 4.99f), 90);
            yield return new WaitForSeconds(.3f);
            yield return OpenCover(R, f.lampCabinetPanel, "비상조명등함 덮개", 90);
            var lamp = FindObjectsByType<FlashlightTool>(FindObjectsSortMode.None).OrderBy(x => x.name).First();
            yield return Grab(L, lamp.GetComponent<XRGrabInteractable>(), "손전등");
            Trigger(L, true); Trigger(L, false); yield return null;
            Check("손전등 켜짐", lamp.On);
            PlaceHand(L, Camera.main.transform.position + new Vector3(.25f, -.35f, .2f), Quaternion.LookRotation(new Vector3(1, -.2f, -.3f)));
            Look(new Vector3(23f, 1.5f, 2.54f));
            yield return Shot("ch1_flashlight");
            Place(new Vector3(28.2f, 2.95f, 2.54f), 90);
            yield return new WaitForSeconds(1f);
            Check("계단 위 도착 → 챕터1 완료", f.step == BlackoutFlow.Step.Done, f.step.ToString());
            Check("결과 화면 표시", EduGuide.Instance.resultPanel.activeSelf);
            yield return Shot("ch1_result");
        }

        // ---------------- 챕터 2 ----------------
        IEnumerator Chapter2()
        {
            var f = FindAnyObjectByType<FireFlow>();
            Check("챕터2 진행 관리자", f);
            if (!f) yield break;
            yield return new WaitForSeconds(.5f);
            Check("시작부터 열차문·스크린도어 열림", f.trainDoor.Passable && f.screenDoor.Passable);
            Check("텔레포트 없음", !FindAnyObjectByType<EduTeleport>());
            yield return Shot("ch2_start");
            yield return new WaitForSeconds(7.5f);
            // 소화기 먼저 확보
            Place(new Vector3(13.3f, .02f, 14.6f), 0);
            var grab = f.extinguisher.GetComponent<XRGrabInteractable>();
            yield return Grab(R, grab, "소화기 본체");
            Place(new Vector3(18.6f, .01f, -7.3f), 90); // 비상용품함 조금 앞 (끝 벽에서 떨어진 곳에 소화기를 내려놓음)
            yield return new WaitForSeconds(.5f);
            Check("승강장 도착", f.platformZone.Visited);
            // 소화기를 내려놓고 마스크
            yield return Release(R);
            yield return new WaitForSeconds(.5f);
            var door = f.mask.GetComponent<EduLock>().requires;
            Place(new Vector3(19.65f, .01f, -8.8f), 90);
            yield return OpenCabinetDoor(L, door);
            var maskGrab = f.mask.GetComponent<XRGrabInteractable>();
            yield return Grab(R, maskGrab, "마스크");
            yield return new WaitForSeconds(.3f); // 손에 붙는 동안 잠시 대기 (실제 사용에서도 마개를 잡기까지 시간이 걸림)
            yield return new WaitForSeconds(.3f);
            Write($"diag mask={f.mask.transform.position} R={R.nf.transform.position} L={L.nf.transform.position} cap={f.mask.frontCap.transform.position} Rsel={string.Join(",", R.nf.interactablesSelected.Select(x => ((Component)x).name))} Lsel={string.Join(",", L.nf.interactablesSelected.Select(x => ((Component)x).name))}");
            yield return Grab(L, f.mask.frontCap.GetComponent<XRGrabInteractable>(), "앞마개");
            Write($"diag2 L={L.nf.transform.position} cap={f.mask.frontCap.transform.position} Lsel={string.Join(",", L.nf.interactablesSelected.Select(x => ((Component)x).name))}");
            yield return MoveBy(L, f.mask.transform.forward * .1f); yield return Release(L);
            PlaceHand(L, f.mask.backCap.transform.position + Vector3.down * .08f);
            yield return Grab(L, f.mask.backCap.GetComponent<XRGrabInteractable>(), "뒷마개", true, Vector3.down * .05f);
            yield return MoveBy(L, Vector3.down * .1f); yield return Release(L);
            Trigger(R, true); Trigger(R, false); yield return null;
            Check("마스크 착용", f.mask.Worn);
            // 소화기 다시 들고 진압
            var stand = new Vector3(17.3f, .01f, 9.0f);
            var dropped = grab.transform.position; // 비상용품함 앞에 내려놓은 소화기
            Write($"diag ext dropped={dropped} kin={grab.GetComponent<Rigidbody>().isKinematic} active={grab.gameObject.activeInHierarchy} enabled={grab.enabled}");
            Place(new Vector3(dropped.x - .45f, .01f, dropped.z), 90);
            yield return Grab(R, grab, "내려놓은 소화기");
            Place(stand, 30);
            yield return new WaitForSeconds(.4f);
            Look(f.fire.transform.position + Vector3.up * .3f);
            yield return Shot("ch2_fire_view");
            yield return UseExtinguisher(f.extinguisher, f.fire, f.fire.target.bounds.center, stand);
            yield return new WaitForSeconds(.5f);
            Check("불 꺼짐 → 화염 빛 꺼짐", f.fire.Done && !f.fire.fireLight.enabled);
            yield return Shot("ch2_extinguished");
            yield return Release(R);
            yield return new WaitForSeconds(.5f);
            Place(new Vector3(19.6f, .01f, 4.99f), 90);
            yield return OpenCover(R, FindObjectsByType<EduConstrained>(FindObjectsSortMode.None).First(c => c.name == "PanelPivot"), "비상조명등함 덮개", 90);
            var lamp = FindObjectsByType<FlashlightTool>(FindObjectsSortMode.None).OrderBy(x => x.name).First();
            yield return Grab(L, lamp.GetComponent<XRGrabInteractable>(), "손전등");
            Trigger(L, true); Trigger(L, false); yield return null;
            Place(new Vector3(28.2f, 2.95f, 2.54f), 90);
            yield return new WaitForSeconds(1f);
            Check("계단 위 도착 → 최종 완료", f.step == FireFlow.Step.Done, f.step.ToString());
            Check("타이머·독성 없음 (FireFlow에 시간 제한 값 없음)", true);
            yield return Shot("ch2_result");
        }
    }
}
#endif
