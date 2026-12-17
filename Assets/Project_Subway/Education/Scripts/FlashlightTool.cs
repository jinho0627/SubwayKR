using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SubwayEdu
{
    /// <summary>
    /// 휴대용 비상조명등(손전등). 비상조명등함 덮개를 들어 올린 뒤(EduLock) 어느 손이든 Grip으로 들고,
    /// 든 손의 Trigger(Activate)로 켜고 끈다. 빛은 손전등 앞쪽(컨트롤러 조준 방향)을 비춘다.
    /// 여러 개가 동시에 켜지지 않도록 하나를 켜면 나머지는 꺼진다.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class FlashlightTool : MonoBehaviour
    {
        public Light beam;
        public Renderer lens;
        public Color lensOn = new Color(1f, .95f, .8f);
        public UnityEvent onPickedUp = new UnityEvent();
        public UnityEvent onTurnedOn = new UnityEvent();

        static readonly List<FlashlightTool> all = new List<FlashlightTool>();
        public bool On { get; private set; }
        public bool Held => grab && grab.isSelected;
        public bool LitAndHeld => On && Held;

        XRGrabInteractable grab;
        Rigidbody body;
        MaterialPropertyBlock mpb;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            mpb = new MaterialPropertyBlock();
            grab.selectEntered.AddListener(a => { onPickedUp.Invoke(); EduGuide.Hint(this, $"{EduHand.LabelOf(a.interactorObject)} Trigger: 손전등 켜기/끄기"); });
            grab.selectExited.AddListener(a => { EduGuide.Hint(this, null); if (body) { body.isKinematic = false; body.useGravity = true; } });
            grab.activated.AddListener(a => Toggle());
            SetOn(false);
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public void Toggle() => SetOn(!On);

        public void SetOn(bool on)
        {
            On = on;
            if (beam) beam.enabled = on;
            if (lens)
            {
                lens.GetPropertyBlock(mpb);
                mpb.SetColor("_EmissionColor", on ? lensOn * 3f : Color.black);
                mpb.SetColor("_BaseColor", on ? lensOn : new Color(.75f, .75f, .7f));
                lens.SetPropertyBlock(mpb);
            }
            if (on)
            {
                foreach (var f in all) if (f != this && f.On) f.SetOn(false);
                EduSound.PlayAt(EduSound.Click, transform.position, .6f);
                onTurnedOn.Invoke();
            }
        }

        public static bool AnyLitAndHeld()
        {
            foreach (var f in all) if (f.LitAndHeld) return true;
            return false;
        }
    }
}
