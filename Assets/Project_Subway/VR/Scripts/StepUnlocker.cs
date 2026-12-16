using System.Collections.Generic;
using UnityEngine;

namespace SubwayVR
{
    /// <summary>
    /// 흐름이 특정 단계에 도달하면 지정한 컴포넌트를 켠다.
    /// 예: 스크린도어가 열리기 전에는 승강장 쪽으로 텔레포트할 수 없게 막아 둠.
    /// </summary>
    public class StepUnlocker : MonoBehaviour
    {
        public EscapeFlowManager manager;
        public EscapeFlowManager.Step step = EscapeFlowManager.Step.ExitToPlatform;
        public List<Behaviour> targets = new List<Behaviour>();

        void Start()
        {
            Set(false);
            manager.onStepChanged.AddListener(s => { if (s >= step) Set(true); });
        }

        void Set(bool on)
        {
            foreach (var t in targets) if (t) t.enabled = on;
        }
    }
}
