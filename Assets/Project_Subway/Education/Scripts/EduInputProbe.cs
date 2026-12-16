using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SubwayEdu
{
    /// <summary>
    /// 실기기 점검용 기록. 헤드셋이 켜져 있을 때만 1.5초마다 Console(Editor.log)에
    /// 손 위치(머리 기준)·추적 상태·Grip/Trigger 값·가까운 대상·잡은 물건을 [EDUPROBE]로 남긴다.
    /// 화면에는 아무것도 띄우지 않는다. 필요 없으면 이 컴포넌트를 끄면 된다.
    /// </summary>
    public class EduInputProbe : MonoBehaviour
    {
        public float interval = 1.5f;
        float next;
        readonly List<IXRInteractable> tmp = new List<IXRInteractable>();

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + interval;
            if (!UnityEngine.XR.XRSettings.isDeviceActive) return;
            var cam = Camera.main;
            var parts = new List<string>();
            foreach (var h in new[] { EduHand.Left, EduHand.Right })
            {
                if (!h) { parts.Add("hand=null"); continue; }
                var nf = h.interactor as NearFarInteractor;
                if (!nf) { parts.Add(h.Label + " nf=null"); continue; }
                tmp.Clear();
                if (nf.isActiveAndEnabled) nf.GetValidTargets(tmp);
                var rel = cam ? cam.transform.InverseTransformPoint(nf.transform.position) : nf.transform.position;
                parts.Add($"{h.Label} active={nf.gameObject.activeInHierarchy} rel={rel.ToString("F2")} grip={nf.selectInput.ReadValue():F2} trig={nf.activateInput.ReadValue():F2} " +
                          $"targets=[{string.Join(",", tmp.Take(3).Select(t => ((Component)t).name))}] hover=[{string.Join(",", nf.interactablesHovered.Take(2).Select(t => ((Component)t).name))}] held=[{string.Join(",", nf.interactablesSelected.Select(t => ((Component)t).name))}] allowSel={nf.allowSelect}");
            }
            Debug.Log("[EDUPROBE] head=" + (cam ? cam.transform.position.ToString("F2") : "-") + " | " + string.Join(" | ", parts));
        }
    }
}