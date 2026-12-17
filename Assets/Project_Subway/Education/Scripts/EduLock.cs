using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SubwayEdu
{
    /// <summary>
    /// 잡을 수 있는 물건(XR Grab Interactable)에 '선행 조건'을 건다.
    /// 예) 비상조명등함 덮개를 열기 전에는 손전등을 꺼낼 수 없다, 보관함 문을 열기 전에는 마스크를 꺼낼 수 없다.
    /// XRI의 Select Filter로 동작하며, 막힐 때 짧은 알림을 띄운다.
    /// </summary>
    [RequireComponent(typeof(XRBaseInteractable))]
    public class EduLock : MonoBehaviour, IXRSelectFilter
    {
        public bool locked;
        public EduConstrained requires;
        [TextArea] public string message = "아직 꺼낼 수 없습니다.";

        XRBaseInteractable interactable;

        void Awake() => interactable = GetComponent<XRBaseInteractable>();
        void OnEnable() => interactable.selectFilters.Add(this);
        void OnDisable() => interactable.selectFilters.Remove(this);

        public bool IsOpen => !locked && (!requires || requires.Completed);

        public bool canProcess => isActiveAndEnabled;

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable target)
        {
            if (IsOpen) return true;
            if (interactor.isSelectActive) EduGuide.Toast(message);
            return false;
        }
    }
}
