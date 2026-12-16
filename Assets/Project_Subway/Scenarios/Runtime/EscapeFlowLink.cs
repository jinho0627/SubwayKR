using System;
using System.Reflection;
using UnityEngine;

namespace SubwayVR.Scenarios
{
    /// <summary>
    /// 기본 탈출 흐름(SubwayVR.EscapeFlowManager)의 단계 변화를 시나리오 이벤트로 옮겨 준다.
    /// 그쪽 코드를 직접 참조하지 않고(이름 기반) 읽기 때문에, 한쪽이 바뀌어도 컴파일이 깨지지 않는다.
    /// </summary>
    public class EscapeFlowLink : MonoBehaviour
    {
        [Tooltip("시나리오 중에는 탈출 흐름 자체 안내 패널을 숨김")] public bool hideFlowHud = true;
        Component flow;
        PropertyInfo current;
        string last;
        float nextSearch;

        void Update()
        {
            if (!flow)
            {
                if (Time.time < nextSearch) return;
                nextSearch = Time.time + 1;
                var type = Type.GetType("SubwayVR.EscapeFlowManager, Assembly-CSharp");
                if (type == null) { enabled = false; return; }
                flow = FindAnyObjectByType(type) as Component;
                if (!flow) return;
                current = type.GetProperty("Current");
                // 시나리오 HUD 와 겹치지 않도록 탈출 흐름 자체 HUD 는 끈다 (안내 화살표는 유지)
                if (hideFlowHud)
                {
                    var hud = type.GetField("showHud");
                    if (hud != null && hud.FieldType == typeof(bool)) hud.SetValue(flow, false);
                }
            }
            if (current == null) return;
            string step = current.GetValue(flow)?.ToString();
            if (step == last) return;
            last = step;
            switch (step)
            {
                case "OpenTrainDoor": ScenarioEvents.Raise(ScenarioEvents.CockOperated); break;
                case "OpenScreenDoor": Raise(ScenarioEvents.CockOperated, ScenarioEvents.TrainDoorOpen); break;
                case "ExitToPlatform": Raise(ScenarioEvents.CockOperated, ScenarioEvents.TrainDoorOpen, ScenarioEvents.ScreenDoorOpen); break;
                case "OpenLampCabinet": Raise(ScenarioEvents.CockOperated, ScenarioEvents.TrainDoorOpen, ScenarioEvents.ScreenDoorOpen, ScenarioEvents.ReachedPlatform); break;
                case "SwitchOnLamp": ScenarioEvents.Raise(ScenarioEvents.LampTaken); break;
                case "FollowExit": Raise(ScenarioEvents.LampTaken, ScenarioEvents.LampOn); break;
                case "Escaped": ScenarioEvents.Raise(ScenarioEvents.ReachedExit); break;
            }
        }

        static void Raise(params string[] ids)
        {
            foreach (var id in ids) ScenarioEvents.Raise(id);
        }
    }
}
