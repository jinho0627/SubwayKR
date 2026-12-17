// 개발 보조용(보고서 캡처): 플레이 중 XR Origin을 옮겨 카메라를 지정 위치·방향에 두고, 필요하면 인터폰 호출을 누른다.
// arg: "x,y,z|yaw"  또는 "x,y,z|yaw|intercom"
using System.IO;
using System.Globalization;
using UnityEngine;

namespace SubwayEdu.EditorTools
{
    public static class EduStage
    {
        public static string Rig()
        {
            if (!Application.isPlaying) return "not playing";
            var p = File.ReadAllText("Temp/ClaudeBridge/arg.txt").Trim().Split('|');
            var c = p[0].Split(',');
            var target = new Vector3(F(c[0]), F(c[1]), F(c[2]));
            float yaw = F(p[1]);
            var cam = Camera.main; if (!cam) return "no camera";
            var origin = Object.FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (!origin) return "no origin";
            var ot = origin.transform;
            float dy = Mathf.DeltaAngle(cam.transform.eulerAngles.y, yaw);
            ot.RotateAround(cam.transform.position, Vector3.up, dy);
            ot.position += target - cam.transform.position;
            string extra = "";
            if (p.Length > 2 && p[2] == "intercom")
            {
                var ic = Object.FindFirstObjectByType<SubwayEdu.IntercomDevice>();
                if (ic) { ic.Press(); extra = " pressed"; }
            }
            return "staged" + extra;
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
