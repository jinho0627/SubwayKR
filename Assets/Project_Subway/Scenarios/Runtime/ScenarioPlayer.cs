using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>플레이어 머리(카메라) 위치와 바닥 기준 머리 높이를 제공.</summary>
    public static class ScenarioPlayer
    {
        static Transform cached;
        static float lastFloor;
        static int floorFrame = -1;
        static float floorY;

        public static Transform Head
        {
            get
            {
                if (cached && cached.gameObject.activeInHierarchy) return cached;
                var cam = Camera.main;
                cached = cam ? cam.transform : null;
                return cached;
            }
        }

        public static Vector3 HeadPosition => Head ? Head.position : Vector3.zero;

        /// <summary>머리 아래 바닥 높이 (레이캐스트, 실패 시 지형 추정).</summary>
        public static float FloorY
        {
            get
            {
                if (floorFrame == Time.frameCount) return floorY;
                floorFrame = Time.frameCount;
                var p = HeadPosition;
                if (Physics.Raycast(p + Vector3.up * .05f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                    lastFloor = hit.point.y;
                else
                    lastFloor = p.y - 1.6f;
                return floorY = lastFloor;
            }
        }

        public static float HeadHeight => HeadPosition.y - FloorY;
    }
}
