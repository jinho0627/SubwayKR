using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SubwayVR
{
    /// <summary>
    /// 휴대용 비상조명등. XRGrabInteractable과 함께 붙인다.
    /// 잡은 상태에서 트리거(Activate)를 당기면 스위치가 눌리며 불이 켜지고 꺼진다.
    /// 비상조명등함 덮개(cabinetPanel)가 열리기 전에는 잡을 수 없다.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class EmergencyLamp : MonoBehaviour
    {
        public PivotGrabInteractable cabinetPanel;
        public Light beam;
        public Renderer lens;
        public Transform switchButton;
        public Color lensOnColor = new Color(1f, .95f, .8f);

        public UnityEvent onTaken = new UnityEvent();
        public UnityEvent onSwitchedOn = new UnityEvent();

        public bool IsOn { get; private set; }
        public bool Taken { get; private set; }

        XRGrabInteractable grab;
        Rigidbody body;
        Vector3 switchRest;
        Material lensMat;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            grab.selectEntered.AddListener(_ => { if (!Taken) { Taken = true; onTaken.Invoke(); } });
            grab.activated.AddListener(_ => Toggle());
            if (switchButton) switchRest = switchButton.localPosition;
            if (lens) lensMat = lens.material;
            SetLight(false);
        }

        void Update()
        {
            bool allowed = cabinetPanel == null || cabinetPanel.Completed;
            if (grab.enabled != allowed && !grab.isSelected) grab.enabled = allowed;
            // 함 안에 걸려 있을 때는 떨어지지 않도록 고정
            if (body && !Taken) body.isKinematic = true;
            // 한 번 꺼낸 뒤 놓으면 바닥으로 떨어져 다시 주울 수 있게 함
            else if (body && Taken && !grab.isSelected && body.isKinematic) body.isKinematic = false;
        }

        public void Toggle() => SetLight(!IsOn);

        public void SetLight(bool on)
        {
            bool wasOn = IsOn;
            IsOn = on;
            if (beam) beam.enabled = on;
            if (switchButton) switchButton.localPosition = switchRest + (on ? new Vector3(0, 0, .003f) : Vector3.zero);
            if (lensMat)
            {
                lensMat.EnableKeyword("_EMISSION");
                lensMat.SetColor("_EmissionColor", on ? lensOnColor * 4f : Color.black);
            }
            if (on && !wasOn) onSwitchedOn.Invoke();
        }
    }
}
