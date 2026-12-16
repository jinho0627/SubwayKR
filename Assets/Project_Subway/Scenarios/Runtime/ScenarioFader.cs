using UnityEngine;
using UnityEngine.Rendering;

namespace SubwayVR.Scenarios
{
    /// <summary>머리를 감싸는 검은 구로 화면을 어둡게/밝게 (VR 에서도 동작, 씬 전환을 가린다).</summary>
    public class ScenarioFader : MonoBehaviour
    {
        Material mat;
        float alpha = 1, target = 1, speed = 2;

        public bool IsDone => Mathf.Approximately(alpha, target);

        public static ScenarioFader Create()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Scenario Fader";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * .3f;
            var f = go.AddComponent<ScenarioFader>();
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            f.mat = new Material(sh);
            f.mat.SetFloat("_Surface", 1);
            f.mat.SetFloat("_Blend", 0);
            f.mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            f.mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            f.mat.SetFloat("_ZWrite", 0);
            f.mat.SetFloat("_ZTest", (float)CompareFunction.Always);
            f.mat.SetFloat("_Cull", 0);
            f.mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            f.mat.SetOverrideTag("RenderType", "Transparent");
            f.mat.renderQueue = 4999;
            r.sharedMaterial = f.mat;
            f.Apply();
            return f;
        }

        /// <summary>0 = 투명, 1 = 검정</summary>
        public void FadeTo(float a, float seconds)
        {
            target = Mathf.Clamp01(a);
            speed = seconds <= 0 ? 1000 : 1 / seconds;
        }

        void LateUpdate()
        {
            alpha = Mathf.MoveTowards(alpha, target, speed * Time.unscaledDeltaTime);
            var head = ScenarioPlayer.Head;
            if (head) transform.position = head.position;
            Apply();
        }

        void Apply()
        {
            if (!mat) return;
            mat.SetColor("_BaseColor", new Color(0, 0, 0, alpha));
            GetComponent<MeshRenderer>().enabled = alpha > .001f;
        }

        void OnDestroy()
        {
            if (mat) Destroy(mat);
        }
    }
}
