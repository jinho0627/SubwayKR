using UnityEngine;

namespace SubwayEdu
{
    /// <summary>
    /// 챕터 1 — 정전과 비상개방.
    /// 열차는 역에 완전히 정차했고 열차문·스크린도어가 맞물린 위치다. 역사는 정전, 열차 안은 최소 조명과 인터폰만 동작하는 가상 상황.
    /// 단계(enum) + switch 로 현재 목표를 정하고, 조건을 만족하면 다음 단계로 넘어간다.
    /// </summary>
    public class BlackoutFlow : MonoBehaviour
    {
        public enum Step { CallDriver, WaitDriver, ReleaseDevice, WaitAir, OpenTrainDoor, OpenScreenDoor, GoPlatform, OpenLampBox, LightOn, Evacuate, Done }

        public IntercomDevice intercom;
        public EmergencyReleaseDevice[] devices;   // 지정 문의 하부 콕크·상부 핸들
        public SlidingDoorPair trainDoor;
        public SlidingDoorPair screenDoor;
        public EduZone platformZone;
        public EduConstrained lampCabinetPanel;
        public EduZone exitZone;

        public Step step { get; private set; } = Step.CallDriver;
        public string ReleasedBy { get; private set; }

        void Start()
        {
            EduGuide.Situation("챕터 1 — 정전\n열차가 역에 완전히 정차한 상태에서 역 전체가 정전되었습니다. 열차 안에는 최소 조명과 인터폰만 동작합니다.");
            foreach (var d in devices)
            {
                d.SetAllowed(false);
                var dev = d;
                d.onReleased.AddListener(() => { if (ReleasedBy == null) ReleasedBy = dev.deviceName; });
            }
            if (intercom) intercom.onCallFinished.AddListener(OnDriverAnswered);
            if (exitZone) exitZone.onEntered.AddListener(() =>
            {
                if (!FlashlightTool.AnyLitAndHeld()) EduGuide.Toast("손전등을 켠 채 들고 대피 지점에 도착하세요.");
            });
            Show();
        }

        void OnDriverAnswered()
        {
            foreach (var d in devices) d.SetAllowed(true);
        }

        void Update()
        {
            var before = step;
            switch (step)
            {
                case Step.CallDriver: if (intercom.Calling || intercom.Finished) step = Step.WaitDriver; break;
                case Step.WaitDriver: if (intercom.Finished) step = Step.ReleaseDevice; break;
                case Step.ReleaseDevice: foreach (var d in devices) if (d.Released) step = Step.WaitAir; break;
                case Step.WaitAir: if (trainDoor.Unlocked) step = Step.OpenTrainDoor; break;
                case Step.OpenTrainDoor: if (trainDoor.Passable) step = Step.OpenScreenDoor; break;
                case Step.OpenScreenDoor: if (screenDoor.Passable) step = Step.GoPlatform; break;
                case Step.GoPlatform: if (platformZone.Visited) step = Step.OpenLampBox; break;
                case Step.OpenLampBox: if (lampCabinetPanel.Completed) step = Step.LightOn; break;
                case Step.LightOn: if (FlashlightTool.AnyLitAndHeld()) step = Step.Evacuate; break;
                case Step.Evacuate: if (exitZone.Inside && FlashlightTool.AnyLitAndHeld()) step = Step.Done; break;
            }
            if (step != before) Show();
        }

        void Show()
        {
            switch (step)
            {
                case Step.CallDriver: EduGuide.Objective("객차 끝 비상인터폰으로 기관사에게 상황을 알리세요. (앞면 호출 버튼을 Grip으로 누르기)"); break;
                case Step.WaitDriver: EduGuide.Objective("기관사의 응답과 안내를 끝까지 들으세요."); break;
                case Step.ReleaseDevice: EduGuide.Objective("안내에 따라 지정 출입문을 수동으로 여세요.\n하부 콕크 또는 상부 핸들 중 하나만 조작하면 됩니다."); break;
                case Step.WaitAir: EduGuide.Objective("잠금이 풀렸습니다. 공기가 빠지는 동안 잠시 기다리세요."); break;
                case Step.OpenTrainDoor: EduGuide.Objective("출입문 문짝을 잡고 옆으로 밀어 지나갈 수 있을 만큼 여세요."); break;
                case Step.OpenScreenDoor: EduGuide.Objective("스크린도어는 따로 엽니다. 문짝의 열차 쪽 손잡이를 당겨 잠금을 풀고 문짝을 옆으로 미세요."); break;
                case Step.GoPlatform: EduGuide.Objective("승강장으로 나가세요."); break;
                case Step.OpenLampBox: EduGuide.Objective("계단 옆 벽의 비상조명등함 덮개를 들어 올리세요."); break;
                case Step.LightOn: EduGuide.Objective("손전등을 잡고 그 손의 Trigger로 켜세요."); break;
                case Step.Evacuate: EduGuide.Objective("초록색 유도등과 '나가는 곳' 표지를 따라 계단 위 대피 지점까지 이동하세요."); break;
                case Step.Done: Finish(); break;
            }
        }

        void Finish()
        {
            EduGuide.Objective("챕터 1 완료");
            EduSound.PlayAt(EduSound.Done, exitZone.transform.position);
            EduGuide.ShowResult("챕터 1 완료 — 정전 대피",
                "● 먼저 인터폰으로 기관사에게 알리고 안내를 따랐습니다.\n" +
                $"● 지정 출입문을 {ReleasedBy ?? "비상개방장치"}로 해제한 뒤 손으로 밀어 열었습니다.\n" +
                "  (콕크·핸들 방식과 대기 시간은 차량마다 다를 수 있습니다)\n" +
                "● 스크린도어는 열차문과 별개로, 수동개방레버로 열었습니다.\n" +
                "● 손전등을 확보하고 유도등을 따라 계단으로 대피했습니다.");
        }
    }
}
