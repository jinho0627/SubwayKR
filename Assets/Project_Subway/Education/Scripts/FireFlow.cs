using System.Collections;
using UnityEngine;

namespace SubwayEdu
{
    /// <summary>
    /// 챕터 2 — 작은 초기 화재 진압과 대피.
    /// 열차문·스크린도어는 처음부터 열려 있다. 역사 조명은 이미 꺼져 있고 화염 빛이 일부를 밝힌다.
    /// 소화기를 열차 안에서 먼저 확보 → 승강장 → 보관함 마스크 착용 → 핀 제거·반대 손 노즐 → 진압 → 소화기 내려놓기 → 손전등 → 대피.
    /// 순서를 일부 바꿔도(예: 핀 먼저 제거) 막히지 않도록, 매 단계 '아직 안 한 첫 번째 항목'을 목표로 보여준다.
    /// 시간 제한·중독·산소·체력 수치와 강제대피 분기는 없다.
    /// </summary>
    public class FireFlow : MonoBehaviour
    {
        public enum Step { Discover, TakeExtinguisher, GoPlatform, WearMask, PullPin, Extinguish, PutDown, Flashlight, Evacuate, Done }

        public ExtinguisherTool extinguisher;
        public EscapeMask mask;
        public SmallFire fire;
        public SlidingDoorPair trainDoor;
        public SlidingDoorPair screenDoor;
        public EduZone platformZone;
        public EduZone exitZone;
        public AudioSource alarm;
        public GameObject sprayPositionMarker;

        public Step step { get; private set; } = Step.Discover;
        bool discovered, extinguisherTaken, done;

        void Start()
        {
            if (trainDoor) trainDoor.SetOpenInstant();
            if (screenDoor) screenDoor.SetOpenInstant();
            EduGuide.HidePanels(situation: false, objective: true, hint: true, subtitle: false, checklist: true); // 화재 씬: 상황 설명·자막·알림 창만 (사용자 요청)
            EduGuide.Situation("챕터 2 — 작은 초기 화재\n승강장 기둥 뒤에서 작은 불이 났습니다. 역사 조명은 이미 꺼져 있습니다. 열차문과 스크린도어는 열려 있습니다.");
            if (extinguisher) extinguisher.onPickedUp.AddListener(() => extinguisherTaken = true);
            if (exitZone) exitZone.onEntered.AddListener(() =>
            {
                if (!fire.Done) EduGuide.Toast("이 체험에서는 작은 불을 끈 뒤 대피합니다. (모든 화재에서 진압이 먼저라는 뜻은 아닙니다)");
                else if (!FlashlightTool.AnyLitAndHeld()) EduGuide.Toast("손전등을 켠 채 들고 대피 지점에 도착하세요.");
            });
            if (fire) fire.onExtinguished.AddListener(() =>
            {
                EduGuide.Toast("불이 꺼졌습니다. 화염 빛이 사라져 더 어두워졌습니다. 소화기를 내려놓고 손전등을 확보하세요.", 5f);
                if (sprayPositionMarker) sprayPositionMarker.SetActive(false);
            });
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            if (alarm) { alarm.clip = EduSound.Alarm; alarm.loop = true; alarm.Play(); }
            EduGuide.Say("(역사 화재경보) 승강장에서 화재가 감지되었습니다.", 3.5f);
            EduGuide.Say("직원에게 신고가 접수되었습니다. 침착하게 행동하세요.", 3.5f);
            yield return new WaitForSeconds(7f);
            if (alarm) alarm.volume *= .35f;
            discovered = true;
        }

        bool Is(Step s)
        {
            switch (s)
            {
                case Step.Discover: return discovered;
                case Step.TakeExtinguisher: return extinguisherTaken;
                case Step.GoPlatform: return platformZone.Visited;
                case Step.WearMask: return mask.Worn;
                case Step.PullPin: return extinguisher.PinRemoved;
                case Step.Extinguish: return fire.Done;
                case Step.PutDown: return fire.Done && !extinguisher.Held;
                case Step.Flashlight: return FlashlightTool.AnyLitAndHeld();
                case Step.Evacuate: return exitZone.Inside && FlashlightTool.AnyLitAndHeld() && fire.Done;
            }
            return false;
        }

        void Update()
        {
            if (done) return;
            var s = Step.Discover;
            while (s < Step.Done && Is(s)) s++;
            if (s != step) { step = s; Show(); }
        }

        void Show()
        {
            switch (step)
            {
                case Step.Discover: EduGuide.Objective("경보를 확인하세요."); break;
                case Step.TakeExtinguisher: EduGuide.Objective("열차 안 객차 끝 벽의 소화기를 먼저 확보하세요. (Grip으로 본체 들기)\n연기 쪽으로 갔다가 돌아오지 않도록 열차 안에서 미리 챙깁니다."); break;
                case Step.GoPlatform: EduGuide.Objective("열린 출입문으로 승강장에 나가세요."); break;
                case Step.WearMask: EduGuide.Objective("승강장 오른쪽 끝 벽의 비상용품함(파란 유리문)에서 마스크를 꺼내 앞뒤 마개를 제거하고 착용하세요.\n(소화기는 바닥에 내려놓거나 반대 손으로 옮겨도 됩니다)"); break;
                case Step.PullPin: EduGuide.Objective("소화기를 들고 반대 손으로 안전핀을 당겨 빼세요."); break;
                case Step.Extinguish: EduGuide.Objective("반대 손으로 호스 끝 노즐을 잡고, 퇴로(계단)를 등진 채 바닥 표시 위치에서 불의 아래쪽을 향해 노즐 손 Trigger로 분사하세요."); break;
                case Step.PutDown: EduGuide.Objective("불이 꺼졌습니다. 소화기를 내려놓으세요. (Grip 놓기)"); break;
                case Step.Flashlight: EduGuide.Objective("계단 옆 비상조명등함을 열고 손전등을 켜세요."); break;
                case Step.Evacuate: EduGuide.Objective("손전등으로 계단을 비추며 유도등을 따라 계단 위 대피 지점까지 이동하세요."); break;
                case Step.Done: Finish(); break;
            }
        }

        void Finish()
        {
            done = true;
            if (alarm) alarm.Stop();
            EduGuide.Objective("챕터 2 완료");
            EduSound.PlayAt(EduSound.Done, exitZone.transform.position);
            EduGuide.ShowResult("최종 완료 — 초기 화재 진압과 대피",
                "● 소화기를 열차 안에서 먼저 확보했습니다.\n" +
                "● 마스크는 정화통 앞·뒤 마개를 모두 뺀 뒤 착용했습니다.\n" +
                "  (실제: 밀봉 포장 개봉 → 마개 제거 → 얼굴 밀착 → 조임끈 고정 → 밀착 확인)\n" +
                "● 퇴로를 확보한 위치에서 불의 아래쪽을 조준해 껐습니다.\n" +
                "  (이 체험의 작은 불 기준이며, 모든 화재에서 진압이 대피보다 먼저라는 뜻은 아닙니다)\n" +
                "● 마스크는 불·열·산소 부족을 막아주지 않습니다. 손전등을 켜고 유도등을 따라 대피했습니다.");
        }
    }
}
