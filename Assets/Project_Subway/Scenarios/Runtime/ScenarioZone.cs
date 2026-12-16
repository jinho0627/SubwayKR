using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>머리가 이 상자 안에 들어오면 eventId 를 한 번 보낸다.</summary>
    public class ScenarioZone : MonoBehaviour
    {
        public string eventId = ScenarioEvents.ReachedExit;
        public Vector3 size = new Vector3(3, 3, 3);
        [Tooltip("이 이벤트가 먼저 일어나야 동작 (비우면 조건 없음)")] public string requires;
        public bool fired;

        void Update()
        {
            if (fired || !ScenarioManager.Running) return;
            if (!string.IsNullOrEmpty(requires) && !ScenarioEvents.HasRaised(requires)) return;
            var local = transform.InverseTransformPoint(ScenarioPlayer.HeadPosition);
            var h = size * .5f;
            if (Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z)
            {
                fired = true;
                ScenarioEvents.Raise(eventId);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0, 1, .4f, .12f);
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.color = new Color(0, .8f, .3f, .9f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
