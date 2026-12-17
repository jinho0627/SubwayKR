using UnityEngine;
using UnityEngine.Events;

namespace SubwayEdu
{
    /// <summary>
    /// 좌우 두 문짝 (열차 출입문, 스크린도어 가동문 공통).
    /// 각 문짝은 EduConstrained(Slide)로 손으로 밀어 연다. 한쪽씩 열 수 있다.
    /// 잠금이 풀리기 전에는 움직이지 않고, 두 문짝 열린 폭의 합이 passWidth 이상이면 '통과 가능'.
    /// </summary>
    public class SlidingDoorPair : MonoBehaviour
    {
        public string doorName = "열차 출입문";
        public EduConstrained leafA, leafB;
        [Tooltip("사람이 지나갈 수 있다고 보는 열린 폭(m)")]
        public float passWidth = 0.6f;
        [TextArea] public string lockedMessage = "문이 잠겨 있습니다. 비상개방장치를 먼저 조작하세요.";
        [Tooltip("수동개방레버를 당기면 그 문짝이 스스로 이만큼(m) 열린다. 0이면 끔")]
        public float autoOpenOnLeafUnlock = 0f;
        public UnityEvent onUnlocked = new UnityEvent();
        public UnityEvent onPassable = new UnityEvent();

        public bool Unlocked { get; private set; }
        public bool Passable { get; private set; }
        public float OpenWidth => (leafA ? Mathf.Abs(leafA.Value) : 0) + (leafB ? Mathf.Abs(leafB.Value) : 0);

        void Awake()
        {
            foreach (var l in new[] { leafA, leafB })
                if (l) { l.lockedMessage = lockedMessage; }
        }

        void Update()
        {
            if (!Passable && OpenWidth >= passWidth)
            {
                Passable = true;
                EduGuide.Toast($"{doorName}이 지나갈 수 있을 만큼 열렸습니다.");
                onPassable.Invoke();
            }
        }

        /// <summary>두 문짝 모두 잠금 해제.</summary>
        public void Unlock()
        {
            if (Unlocked) return;
            Unlocked = true;
            if (leafA) leafA.Unlock();
            if (leafB) leafB.Unlock();
            onUnlocked.Invoke();
        }

        /// <summary>문짝 하나만 잠금 해제 (스크린도어처럼 문짝마다 수동개방레버가 있는 경우).</summary>
        public void UnlockLeaf(int index)
        {
            var l = index == 0 ? leafA : leafB;
            if (l) l.Unlock();
            if (l && autoOpenOnLeafUnlock > 0) StartCoroutine(AutoOpen(l, autoOpenOnLeafUnlock));
            if (!Unlocked) { Unlocked = true; onUnlocked.Invoke(); }
        }

        System.Collections.IEnumerator AutoOpen(EduConstrained l, float to)
        {
            float sign = Mathf.Abs(l.max) >= Mathf.Abs(l.min) ? 1 : -1;
            float from = l.Value, target = sign * Mathf.Min(to, Mathf.Max(Mathf.Abs(l.max), Mathf.Abs(l.min)));
            for (float t = 0; t < 1; t += Time.deltaTime / .8f)
            {
                if (l.Held) yield break; // 손으로 잡으면 손을 따름
                l.SetValue(Mathf.Lerp(from, target, Mathf.SmoothStep(0, 1, t)));
                yield return null;
            }
            if (!l.Held) l.SetValue(target);
        }

        /// <summary>처음부터 열린 상태로 (챕터 2).</summary>
        public void SetOpenInstant()
        {
            Unlocked = true;
            if (leafA) { leafA.Unlock(); leafA.SetValue(Mathf.Abs(leafA.max) > Mathf.Abs(leafA.min) ? leafA.max : leafA.min); }
            if (leafB) { leafB.Unlock(); leafB.SetValue(Mathf.Abs(leafB.max) > Mathf.Abs(leafB.min) ? leafB.max : leafB.min); }
            Passable = true;
        }
    }
}
