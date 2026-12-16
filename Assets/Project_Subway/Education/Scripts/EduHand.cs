using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SubwayEdu
{
    /// <summary>
    /// 한 손(컨트롤러)의 상태. 9장 XRI의 Near-Far Interactor 하나를 감싼다.
    /// - 지금 이 손이 무엇을 잡고 있는지 (Select 이벤트로 판단)
    /// - 물건을 쥔 손은 UI 레이를 끈다 → 도구를 쥔 손의 Trigger가 뒤쪽 UI를 누르지 않는다
    /// - 가까이 있는 장치만 잡을 수 있게 거리 필터를 건다 (벽 너머 원격 조작 방지)
    /// - 가리키는 장치의 이름·조작법을 자막에 보여준다
    /// </summary>
    public class EduHand : MonoBehaviour, IXRSelectFilter
    {
        public enum Side { Left, Right }
        public Side side;
        public XRBaseInteractor interactor;
        [Tooltip("EduInfo가 없는 물건을 잡을 수 있는 최대 거리(m)")]
        public float defaultReach = 0.45f;
        [Tooltip("모든 물건에 적용되는 최소 잡기 거리(m). 실기기에서 0.2m는 너무 짧았음")]
        public float minReach = 0.45f;

        public static EduHand Left, Right;
        public string Label => side == Side.Left ? "왼손" : "오른손";
        public bool IsHolding => interactor && interactor.hasSelection;
        public IXRSelectInteractable Held => IsHolding ? interactor.interactablesSelected[0] : null;
        public EduHand Other => side == Side.Left ? Right : Left;

        void Awake()
        {
            if (side == Side.Left) Left = this; else Right = this;
            if (!interactor) interactor = GetComponentInChildren<NearFarInteractor>(true);
        }

        void OnEnable()
        {
            if (!interactor) return;
            interactor.selectFilters.Add(this);
            interactor.selectEntered.AddListener(OnSelect);
            interactor.selectExited.AddListener(OnDeselect);
            interactor.hoverEntered.AddListener(OnHover);
            interactor.hoverExited.AddListener(OnUnhover);
        }

        void OnDisable()
        {
            if (!interactor) return;
            interactor.selectFilters.Remove(this);
            interactor.selectEntered.RemoveListener(OnSelect);
            interactor.selectExited.RemoveListener(OnDeselect);
            interactor.hoverEntered.RemoveListener(OnHover);
            interactor.hoverExited.RemoveListener(OnUnhover);
        }

        /// <summary>interactor 가 어느 손인지 찾는다 (실제 Select 이벤트의 interactorObject 기준).</summary>
        public static EduHand Of(IXRInteractor i)
        {
            if (i == null) return null;
            var c = i as Component;
            return c ? c.GetComponentInParent<EduHand>() : null;
        }

        public static string LabelOf(IXRInteractor i) { var h = Of(i); return h ? h.Label : "그 손"; }

        void OnSelect(SelectEnterEventArgs a)
        {
            UpdateUIRay();
            var info = (a.interactableObject as Component)?.GetComponent<EduInfo>();
            if (info && !string.IsNullOrEmpty(info.heldHint)) EduGuide.Hint(this, info.Format(info.heldHint, this));
        }

        void OnDeselect(SelectExitEventArgs a)
        {
            UpdateUIRay();
            EduGuide.Hint(this, null);
        }

        void OnHover(HoverEnterEventArgs a)
        {
            if (IsHolding) return;
            var info = (a.interactableObject as Component)?.GetComponent<EduInfo>();
            if (info) EduGuide.Hint(this, info.Format(info.HoverText, this));
        }

        void OnUnhover(HoverExitEventArgs a)
        {
            if (IsHolding) return;
            var info = (a.interactableObject as Component)?.GetComponent<EduInfo>();
            if (info) EduGuide.Hint(this, null);
        }

        void UpdateUIRay()
        {
            if (interactor is NearFarInteractor nf) nf.enableUIInteraction = !IsHolding;
        }

        /// <summary>외부(텔레포트 조준 등)에서 잠시 새 물건 선택을 막는다.</summary>
        public void BlockNewSelect(bool block)
        {
            if (!interactor) return;
            interactor.allowSelect = !block || IsHolding;
            interactor.allowHover = !block || IsHolding;
        }

        // ---------- IXRSelectFilter: 손에서 가까운 물건만 잡기 ----------
        public bool canProcess => isActiveAndEnabled;

        public bool Process(IXRSelectInteractor sel, IXRSelectInteractable target)
        {
            var ib = target as XRBaseInteractable;
            if (!ib) return true;
            // 이미 잡고 있는 것은 계속 유지
            if (ib.isSelected && ib.interactorsSelecting.Contains(sel)) return true;
            // 끼워진 부품(안전핀·마개)은 본체를 '반대 손'이 들고 있을 때만 잡힌다 → 그 전에는 본체가 잡힘
            var part = ib.GetComponent<EduPullPart>();
            if (part && !part.Removed && !(part.owner && part.owner.isSelected && !part.owner.interactorsSelecting.Contains(sel))) return false;
            // 부품이 아직 끼워진 본체는 반대 손으로 빼앗아 잡지 않는다 (그 손은 부품을 잡아야 하므로)
            if (ib.isSelected)
                foreach (var p in ib.GetComponentsInChildren<EduPullPart>()) if (!p.Removed) return false;
            var info = ib.GetComponent<EduInfo>();
            float max = Mathf.Max(info && info.reach > 0 ? info.reach : defaultReach, minReach);
            Vector3 hand = interactor.transform.position;
            float best = float.MaxValue; Vector3 bestPoint = hand;
            foreach (var c in ib.colliders)
            {
                if (!c || !c.enabled) continue;
                Vector3 p = (c is MeshCollider mc && !mc.convex) ? c.bounds.ClosestPoint(hand) : c.ClosestPoint(hand);
                float d = (p - hand).magnitude;
                if (d < best) { best = d; bestPoint = p; }
            }
            if (best > max) return false;
            // 먼 거리 조준을 허용한 장치는 사이에 벽이 없는지 확인
            if (best > .25f && Physics.Linecast(hand, bestPoint, out var hit, ~0, QueryTriggerInteraction.Ignore))
            {
                var hitI = hit.collider.GetComponentInParent<XRBaseInteractable>();
                if (hitI != ib && (hit.point - bestPoint).sqrMagnitude > .0025f) return false;
            }
            return true;
        }
    }
}
