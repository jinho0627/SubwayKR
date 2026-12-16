using System;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    [Serializable]
    public class ScenarioObjective
    {
        [Tooltip("이 목표를 완료시키는 이벤트 id. ScenarioEvents.Raise(id) 또는 ScenarioZone/LookTarget/FireHazard 가 보냄")]
        public string eventId;
        [Tooltip("화면에 표시할 목표 문구")]
        public string title;
        [TextArea] public string hint;
        [Tooltip("선택 목표는 다음 필수 목표가 완료되면 건너뜀")]
        public bool optional;
        [Tooltip("갈림길: 비워 두면 공통 목표. 같은 이름끼리 한 갈래 (예: extinguish / evacuate). 한 갈래의 목표를 하나라도 하면 그 갈래로 정해지고 나머지 갈래는 사라진다")]
        public string branch;
    }

    /// <summary>시나리오 한 개의 설정. 씬에 배치된 위험요소(연기/불)와 별개로 규칙·연출 값을 담는다.</summary>
    [CreateAssetMenu(menuName = "SubwayVR/Scenario Definition", fileName = "Scenario")]
    public class ScenarioDefinition : ScriptableObject
    {
        [Header("기본 정보")]
        public string scenarioId = "smoke";
        public string displayName = "연기로 시야가 차단된 상황";
        [TextArea(3, 8)] public string briefing;
        [Tooltip("0 이면 제한 없음 (초)")] public float timeLimit = 0;

        [Header("연기 / 시야")]
        public Color fogColor = new Color(.24f, .23f, .22f);
        [Tooltip("연기 구역 밖 기본 안개 농도")] public float baseFogDensity = .01f;
        [Tooltip("연기 구역 안, 서 있을 때 최대 농도")] public float standingFogDensity = .35f;
        [Tooltip("연기 구역 안, 자세를 낮췄을 때 최대 농도")] public float crouchedFogDensity = .08f;
        [Tooltip("이 높이(바닥 기준, m)보다 머리가 낮으면 자세를 낮춘 것으로 본다")] public float crouchHeight = 1.15f;
        [Tooltip("연기 농도가 최대치에 도달하기까지 걸리는 시간(초)")] public float smokeBuildUpTime = 25;

        [Header("연기 노출")]
        [Tooltip("짙은 연기 속에 서 있을 때 초당 노출 증가량 (100 이면 실패)")] public float exposurePerSecond = 4;
        [Tooltip("자세를 낮추면 노출 증가량에 곱해지는 값")] public float crouchExposureFactor = .25f;
        public bool failOnFullExposure = true;

        [Header("조명")]
        [Range(0, 1)] public float normalLightScale = 1;
        [Tooltip("정전 후 비상조명만 남는 연출")] public bool powerFailure;
        [Tooltip("정전이 일어나는 시점(초)")] public float powerFailureAt = 8;
        [Range(0, 1)] public float emergencyLightScale = .18f;
        public bool flickerLights;
        public Color ambientColor = new Color(.62f, .65f, .69f);

        [Header("경보 / 안내방송")]
        public bool alarm = true;
        [Tooltip("안내방송 자막 (순서대로 표시)")] [TextArea] public string[] announcements;
        public float announcementInterval = 9;

        [Header("환경 변경")]
        [Tooltip("환경 씬에서 숨길 오브젝트 (이름|최소z|최대z). 예: Tunnel end|30|40")]
        public string[] hideInEnvironment;

        [Header("목표")]
        public ScenarioObjective[] objectives;

        [Header("결과")]
        [TextArea(2, 6)] public string successDebrief;
        [TextArea(2, 6)] public string failDebrief;
        [Tooltip("다른 방법으로 끝나는 성공 (예: 작은 불 초기 진화 = fire_out). 비우면 없음")]
        public string altSuccessEvent;
        public string altSuccessTitle = "초기 진화 성공";
        [TextArea(2, 6)] public string altSuccessDebrief;
    }
}
