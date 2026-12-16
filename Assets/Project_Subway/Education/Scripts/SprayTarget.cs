using UnityEngine;
using UnityEngine.Events;

namespace SubwayEdu
{
    /// <summary>
    /// 연습용 분사 표적. 아래쪽 목표 영역에 분말이 닿은 시간을 채우면 완료되고 표시판이 초록색으로 바뀐다.
    /// </summary>
    public class SprayTarget : MonoBehaviour, ISprayTarget
    {
        public float requiredSprayTime = 2f;
        public Transform fillBar;
        public Renderer indicator;
        public UnityEvent onCompleted = new UnityEvent();

        public float Progress { get; private set; }
        public bool Done { get; private set; }

        public void ApplySpray(float seconds)
        {
            if (Done) return;
            Progress = Mathf.Clamp01(Progress + seconds / requiredSprayTime);
            if (fillBar) fillBar.localScale = new Vector3(Progress, 1, 1);
            if (Progress >= 1)
            {
                Done = true;
                if (indicator) indicator.material.color = new Color(.2f, .8f, .3f);
                EduSound.PlayAt(EduSound.Done, transform.position);
                EduGuide.Toast("표적 명중! 분사 연습 완료.");
                onCompleted.Invoke();
            }
        }
    }
}
