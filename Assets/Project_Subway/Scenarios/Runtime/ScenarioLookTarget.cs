using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>플레이어가 일정 거리 안에서 이 대상을 바라보면 eventId 를 보낸다 (예: 화재 위치 확인).</summary>
    public class ScenarioLookTarget : MonoBehaviour
    {
        public string eventId = "fire_spotted";
        public float maxDistance = 7;
        public float maxAngle = 18;
        public float holdSeconds = .6f;
        float held;
        bool fired;

        void Update()
        {
            if (fired || !ScenarioManager.Running || !ScenarioPlayer.Head) return;
            var head = ScenarioPlayer.Head;
            var to = transform.position - head.position;
            bool ok = to.magnitude <= maxDistance && Vector3.Angle(head.forward, to) <= maxAngle;
            held = ok ? held + Time.deltaTime : 0;
            if (held >= holdSeconds)
            {
                fired = true;
                ScenarioEvents.Raise(eventId);
            }
        }
    }
}
