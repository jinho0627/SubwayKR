using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace SubwayEdu
{
    /// <summary>
    /// 연습 씬 진행. 재난이 없는 밝은 역에서 장치 위치와 조작을 익힌다.
    /// 필수 연습은 실제 동작(완료 이벤트)으로만 체크된다. 순서는 안내만 하고, 틀린 순서로 했다고 초기화하거나 벌점을 주지 않는다.
    /// 모두 끝나면 '훈련 시작' 버튼이 켜져 챕터 1로 간다.
    /// </summary>
    public class PracticeFlow : MonoBehaviour
    {
        public enum Item { Teleport, LowerCock, UpperHandle, Intercom, Extinguisher, TrainDoor, ScreenDoor, Mask, Flashlight, Facilities }

        [Header("장치 참조")]
        public EduTeleport teleport;
        public EmergencyReleaseDevice lowerCock;
        public EmergencyReleaseDevice upperHandle;
        public IntercomDevice intercom;
        public ExtinguisherTool extinguisher;
        public SprayTarget sprayTarget;
        public SlidingDoorPair trainDoor;
        public SlidingDoorPair screenDoor;
        public EscapeMask mask;
        public EduConstrained lampCabinetPanel;
        public FlashlightTool[] flashlights;
        public EduZone hydrantZone;
        public EduZone stairZone;
        public TeleportationAnchor[] platformAnchors;
        public Button startButton;

        readonly bool[] done = new bool[10];

        static readonly string[] Names =
        {
            "X 텔레포트 (빛나는 바닥 표식)",
            "하부 콕크: 덮개 열기 → 레버 해제",
            "상부 핸들: 덮개 열기 → 핸들 돌리기",
            "객차 끝 인터폰 호출",
            "소화기: 들기 → 핀 제거 → 표적에 분사",
            "지정 열차문 손으로 밀어 열기",
            "스크린도어 수동개방레버 → 문 열기",
            "비상용품함 마스크: 앞뒤 마개 제거 → 착용",
            "비상조명등함 열기 → 손전등 점등",
            "소화전·출구 계단 위치 확인",
        };

        static readonly string[] Tips =
        {
            "왼손 조준선을 빛나는 바닥 표식에 맞추고(선이 하늘색) X를 누르면 이동합니다 (연습에서만).",
            "좌석 아래 하부 콕크: 덮개를 잡아 연 뒤 안쪽 수평 손잡이를 잡고 몸 쪽으로 당겨 돌리세요. 바닥 근처라 서서도 조금 떨어져 잡을 수 있습니다.",
            "출입문 옆 위쪽 원형 핸들: 덮개를 연 뒤 핸들을 잡고 화살표 방향으로 돌리세요.\n※ 하부·상부는 차량마다 다른 방식입니다. 교육 편의상 한 열차에서 둘 다 연습합니다.",
            "객차 끝 인터폰: 앞면 호출 버튼을 Grip으로 누르세요. (가상의 통화)",
            "객차 끝 벽의 소화기: 한 손으로 본체를 들고 반대 손으로 핀을 뺀 뒤, 그 손으로 호스 끝 노즐을 잡고 노즐 손 Trigger로 표적 아래쪽에 분사.\n※ 실제로는 본체 손잡이를 쥐어 분사합니다. 노즐 손 Trigger는 VR 단순화입니다.",
            "개폐장치로 잠금이 풀린 뒤(공기 빠짐 대기) 문짝을 잡고 옆으로 미세요. 한쪽씩 열어도 됩니다.",
            "스크린도어 문짝의 열차 쪽 손잡이를 잡아 몸 쪽으로 당겨 잠금을 푼 뒤, 문짝을 잡고 옆으로 미세요.",
            "승강장 오른쪽 끝 비상용품함: 위 칸 유리문을 옆으로 밀어 열고 마스크를 든 뒤 반대 손으로 정화통 앞·뒤 마개를 각각 당겨 빼고, 든 손 Trigger로 착용.\n※ 실제 비치품은 밀봉 포장을 뜯고 사용합니다. 이 연습용 마스크는 개봉된 상태입니다.",
            "비상조명등함 덮개를 들어 올리고 손전등을 잡은 뒤 그 손의 Trigger로 켜세요.",
            "소화전(조작하지 않음)과 출구 계단의 위치를 확인하세요. 표지 근처로 가 보세요.",
        };

        bool finished;

        void Start()
        {
            EduGuide.HidePanels(situation: true, objective: true, hint: false, subtitle: false, checklist: false); // 연습 씬은 체크리스트·알림·장치 안내 창만 보인다 (사용자 요청)
            EduGuide.Situation("연습 — 재난이 없는 밝은 역입니다. 장치의 위치와 조작을 익히세요.");
            if (teleport) teleport.onTeleported += () => Mark(Item.Teleport);
            if (lowerCock) lowerCock.onReleased.AddListener(() => Mark(Item.LowerCock));
            if (upperHandle) upperHandle.onReleased.AddListener(() => Mark(Item.UpperHandle));
            if (intercom) intercom.onCallFinished.AddListener(() => Mark(Item.Intercom));
            if (sprayTarget) sprayTarget.onCompleted.AddListener(() => Mark(Item.Extinguisher));
            if (trainDoor) trainDoor.onPassable.AddListener(() => { Mark(Item.TrainDoor); UpdateAnchors(); });
            if (screenDoor) screenDoor.onPassable.AddListener(() => { Mark(Item.ScreenDoor); UpdateAnchors(); });
            if (mask) mask.onWorn.AddListener(() => Mark(Item.Mask));
            foreach (var f in flashlights)
                f.onTurnedOn.AddListener(() => { if (FlashlightTool.AnyLitAndHeld()) Mark(Item.Flashlight); });
            if (hydrantZone) hydrantZone.onEntered.AddListener(CheckFacilities);
            if (stairZone) stairZone.onEntered.AddListener(CheckFacilities);
            if (startButton) startButton.interactable = false;
            UpdateAnchors();
            Refresh();
        }

        void CheckFacilities()
        {
            if (hydrantZone && hydrantZone.Visited && stairZone && stairZone.Visited) Mark(Item.Facilities);
            Refresh();
        }

        void UpdateAnchors()
        {
            // 닫힌 문을 텔레포트로 통과하지 못하게: 두 문이 모두 열린 뒤에만 승강장 표식을 켠다
            bool open = trainDoor && trainDoor.Passable && screenDoor && screenDoor.Passable;
            foreach (var a in platformAnchors) if (a) a.gameObject.SetActive(open);
        }

        public void Mark(Item item)
        {
            if (done[(int)item]) return; // 중복 완료 방지
            done[(int)item] = true;
            EduGuide.Toast("연습 완료: " + Names[(int)item]);
            Refresh();
        }

        public bool IsDone(Item i) => done[(int)i];

        void Refresh()
        {
            var sb = new StringBuilder("<b>필수 연습</b>\n");
            int next = -1, count = 0;
            for (int i = 0; i < done.Length; i++)
            {
                if (done[i]) count++;
                else if (next < 0) next = i;
                sb.Append(done[i] ? "<color=#7CFC9A>✔ " : (i == next ? "<color=#FFD54A>▶ " : "<color=#DDDDDD>□ ")).Append(Names[i]).Append("</color>\n");
            }
            sb.Append($"\n{count} / {done.Length} 완료");
            EduGuide.Checklist(sb.ToString());
            if (next >= 0) EduGuide.Objective("다음 연습: " + Names[next] + "\n" + Tips[next]);
            else if (!finished)
            {
                finished = true;
                EduGuide.Objective("필수 연습을 모두 마쳤습니다. 빈손 레이로 [훈련 시작] 버튼을 가리키고 Trigger를 누르세요.");
                if (startButton) startButton.interactable = true;
                EduSound.PlayAt(EduSound.Done, Camera.main ? Camera.main.transform.position : Vector3.zero);
            }
        }
    }
}
