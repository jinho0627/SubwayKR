using System;
using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>
    /// 시나리오 진행용 이벤트 버스. 다른 시스템(탈출 흐름, 소화기 등)은 이 클래스만 알면 된다.
    /// 예) 열차문이 열리면 ScenarioEvents.Raise("train_door_open");
    /// </summary>
    public static class ScenarioEvents
    {
        // 표준 이벤트 id (탈출 흐름 쪽에서 아래 이름으로 Raise 해 주면 목표가 자동 완료됨)
        public const string Crouched = "crouched";                 // 자세 낮춤 (자동)
        public const string CockOperated = "emergency_cock";       // 비상개폐장치 조작 완료
        public const string TrainDoorOpen = "train_door_open";     // 열차문 개방
        public const string ScreenDoorOpen = "screen_door_open";   // 스크린도어 개방
        public const string LampTaken = "lamp_taken";              // 휴대용 비상조명등 꺼냄
        public const string LampOn = "lamp_on";                    // 조명등 켬
        public const string IntercomCalled = "intercom_called";    // 비상인터폰 신고
        public const string FireExtinguished = "fire_out";         // 불 진화 (FireHazard 가 자동 Raise)
        public const string ReachedPlatform = "reached_platform";
        public const string ReachedExit = "reached_exit";
        public const string ReachedTrack = "reached_track";
        public const string ReachedSafeZone = "reached_safe_zone";

        static readonly HashSet<string> raised = new HashSet<string>();
        public static event Action<string> OnEvent;

        public static void Raise(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            bool first = raised.Add(id);
            if (first) Debug.Log("[SubwayVR] Scenario event: " + id);
            OnEvent?.Invoke(id);
        }

        public static bool HasRaised(string id) => raised.Contains(id);

        public static void Reset() => raised.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void DomainReset()
        {
            raised.Clear();
            OnEvent = null;
        }
    }
}
