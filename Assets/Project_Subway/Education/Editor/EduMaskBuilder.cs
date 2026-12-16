// 화재 대피용 마스크(훈련용) 프리팹을 코드로 만든다.
// 외형은 참고사진(은색 후드 + 넓은 투명 창 + 빨간 원형 정화통 + 빨간 조임끈)을 단순화한 저폴리 모델이며
// 특정 제품과 같은 모델·성능이라는 뜻이 아니다.
// 메뉴: Tools/SubwayEdu/마스크 프리팹 다시 만들기  (같은 경로를 덮어쓴다)
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SubwayEdu.EditorTools
{
    public static class EduMaskBuilder
    {
        public const string PrefabPath = EduMeshKit.Root + "Prefabs/EscapeMask_Training.prefab";

        [MenuItem("Tools/SubwayEdu/마스크 프리팹 다시 만들기")]
        static void Menu() => Debug.Log(Build());

        // ---------------- 형태 (참고사진: 은박 후드가 어깨까지 덮고, 넓은 사각 창, 오른쪽 입가에 빨간 정화통, 빨간 조임끈) ----------------
        // 후드 단면 프로파일 (y, 좌우 반지름, 앞뒤 반지름). 위는 머리, 아래는 어깨로 퍼지는 망토.
        static readonly Vector3[] Profile =
        {
            new Vector3(.170f, .000f, .000f), new Vector3(.167f, .060f, .065f), new Vector3(.158f, .105f, .112f),
            new Vector3(.140f, .126f, .134f), new Vector3(.110f, .134f, .142f), new Vector3(.060f, .136f, .145f),
            new Vector3(.000f, .136f, .146f), new Vector3(-.060f, .137f, .147f), new Vector3(-.110f, .140f, .150f),
            new Vector3(-.150f, .150f, .160f), new Vector3(-.190f, .168f, .176f), new Vector3(-.215f, .182f, .188f),
        };
        const float Top = .170f, Bottom = -.215f;
        // 창(바이저): 앞쪽(lon 0) 넓은 직사각형. lon ±VisorLon(도), y = VisorY ± VisorH
        const float VisorLon = 50f, VisorY = .045f, VisorH = .048f;
        static Vector2 Radii(float y)
        {
            for (int i = 0; i < Profile.Length - 1; i++)
            {
                var a = Profile[i]; var b = Profile[i + 1];
                if (y <= a.x && y >= b.x)
                {
                    float t = Mathf.InverseLerp(a.x, b.x, y);
                    t = t * t * (3 - 2 * t) * .35f + t * .65f;
                    return new Vector2(Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.z, b.z, t));
                }
            }
            return new Vector2(Profile[Profile.Length - 1].y, Profile[Profile.Length - 1].z);
        }

        static Vector3 Surf(float lonDeg, float y)
        {
            var r = Radii(y);
            float l = lonDeg * Mathf.Deg2Rad;
            // 얼굴 앞부분은 약간 평평하게 (창이 붙는 면)
            float flat = Mathf.Pow(Mathf.Max(0, Mathf.Cos(l)), 6) * Mathf.Clamp01(1 - Mathf.Abs(y - .02f) / .14f);
            // 단면을 둥근 사각형(스쿼클)으로 → 사진처럼 각진 후드
            float s = Mathf.Sin(l), co = Mathf.Cos(l);
            float sx = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .62f), sz = Mathf.Sign(co) * Mathf.Pow(Mathf.Abs(co), .62f);
            return new Vector3(sx * r.x, y, sz * r.y * (1 - .06f * flat));
        }

        static Vector3 SurfNormal(float lonDeg, float y)
        {
            var p = Surf(lonDeg, y);
            var du = Surf(lonDeg + .5f, y) - Surf(lonDeg - .5f, y);
            var dv = Surf(lonDeg, y + .002f) - Surf(lonDeg, y - .002f);
            var n = Vector3.Cross(dv, du).normalized;
            if (Vector3.Dot(n, new Vector3(p.x, 0, p.z)) < 0) n = -n;
            if (y > Top - .005f) n = Vector3.up;
            return n;
        }

        // 둥근 사각형 판정값: 1 = 창 테두리, <1 안쪽
        static float VisorF(float lonDeg, float y)
        {
            float u = lonDeg / VisorLon, v = (y - VisorY) / VisorH;
            return Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 9) + Mathf.Pow(Mathf.Abs(v), 9), 1f / 9);
        }

        static Vector2 VisorPoint(float t, float scale)
        {
            float c = Mathf.Cos(t), s = Mathf.Sin(t);
            float u = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .22f), v = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .22f);
            return new Vector2(u * VisorLon * scale, VisorY + v * VisorH * scale);
        }

        // 은박 주름: 몇 개의 사인·펄린을 섞은 법선 방향 변위. 창 둘레와 조임끈 높이에서는 작게.
        static float Crinkle(float lonDeg, float y)
        {
            float l = lonDeg * Mathf.Deg2Rad;
            float n = Mathf.PerlinNoise(Mathf.Cos(l) * 3.1f + 7, y * 22 + Mathf.Sin(l) * 3.1f) - .5f;
            n += (Mathf.PerlinNoise(Mathf.Cos(l) * 9 + 2, y * 60 + Mathf.Sin(l) * 9) - .5f) * .55f;
            n += Mathf.Sin(lonDeg * .21f + y * 55) * .18f + Mathf.Sin(lonDeg * .07f - y * 31 + 1.3f) * .25f;
            float amp = y < -.13f ? Mathf.Lerp(.008f, .013f, Mathf.InverseLerp(-.13f, Bottom, y)) : .0075f;
            amp *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.12f, 1.4f, VisorF(lonDeg, y)));
            amp *= Mathf.Lerp(.45f, 1, Mathf.InverseLerp(.008f, .035f, Mathf.Abs(y - StrapY)));
            amp *= Mathf.InverseLerp(Top, Top - .03f, y);
            return n * amp;
        }

        const float StrapY = -.100f;

        static Mesh HoodMesh()
        {
            const int segs = 56, rings = 36;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            var grid = new Vector3[rings + 1, segs + 1];
            var lons = new float[segs + 1]; var ys = new float[rings + 1];
            for (int j = 0; j <= segs; j++) lons[j] = -180 + 360f * j / segs;
            for (int i = 0; i <= rings; i++)
            {
                float t = i / (float)rings;
                ys[i] = Mathf.Lerp(Top, Bottom, t * t * .35f + t * .65f);
            }
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j <= segs; j++)
                {
                    float lon = lons[j], y = ys[i];
                    if (i == rings) y += (Mathf.PerlinNoise(lon * .05f, 3) - .5f) * .03f; // 아랫단을 불규칙하게
                    var p = Surf(lon, y) + SurfNormal(lon, y) * Crinkle(j == segs ? lons[0] : lon, y);
                    grid[i, j] = p;
                }
            // 평면 음영(면마다 정점 분리) → 구겨진 은박처럼 보이게
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    float lc = (lons[j] + lons[j + 1]) * .5f, yc = (ys[i] + ys[i + 1]) * .5f;
                    if (VisorF(lc, yc) < 1.07f) continue; // 창 자리는 뚫는다
                    var a = grid[i, j]; var b = grid[i, j + 1]; var c = grid[i + 1, j]; var d = grid[i + 1, j + 1];
                    void Tri(Vector3 p0, Vector3 p1, Vector3 p2)
                    {
                        int k = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2);
                        uvs.Add(new Vector2(p0.x * 4, p0.y * 4)); uvs.Add(new Vector2(p1.x * 4, p1.y * 4)); uvs.Add(new Vector2(p2.x * 4, p2.y * 4));
                        tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
                    }
                    if (((i + j) & 1) == 0) { Tri(a, b, c); Tri(b, d, c); } else { Tri(a, b, d); Tri(a, d, c); }
                }
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            // 바깥쪽을 향하게 (삼각형 감는 방향 확인)
            var n = m.normals; int outward = 0;
            for (int k = 0; k < n.Length; k += 3) if (Vector3.Dot(n[k], new Vector3(verts[k].x, 0, verts[k].z)) > 0) outward++;
            if (outward < n.Length / 6) { for (int k = 0; k < tris.Count; k += 3) { int tmp = tris[k + 1]; tris[k + 1] = tris[k + 2]; tris[k + 2] = tmp; } m.SetTriangles(tris, 0); m.RecalculateNormals(); }
            return m;
        }

        static Mesh VisorGlass()
        {
            const int N = 64;
            var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
            v.Add(Surf(0, VisorY) + SurfNormal(0, VisorY) * .010f); uv.Add(new Vector2(.5f, .5f));
            for (int k = 0; k <= N; k++)
            {
                var q = VisorPoint(k / (float)N * Mathf.PI * 2, 1.02f);
                v.Add(Surf(q.x, q.y) + SurfNormal(q.x, q.y) * .003f);
                uv.Add(new Vector2(q.x / VisorLon * .5f + .5f, (q.y - VisorY) / VisorH * .5f + .5f));
            }
            // 가운데가 살짝 볼록하도록 링 하나 추가
            int ring = v.Count;
            for (int k = 0; k <= N; k++)
            {
                var q = VisorPoint(k / (float)N * Mathf.PI * 2, .6f);
                v.Add(Surf(q.x, q.y) + SurfNormal(q.x, q.y) * .008f);
                uv.Add(new Vector2(q.x / VisorLon * .5f + .5f, (q.y - VisorY) / VisorH * .5f + .5f));
            }
            for (int k = 0; k < N; k++)
            {
                tri.AddRange(new[] { 0, ring + k + 1, ring + k });
                int o0 = 1 + k, o1 = 2 + k, i0 = ring + k, i1 = ring + k + 1;
                tri.AddRange(new[] { i0, i1, o0, i1, o1, o0 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals();
            FixOutward(m, Vector3.forward);
            return m;
        }

        static Mesh VisorGasket()
        {
            const int N = 72;
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int k = 0; k <= N; k++)
            {
                float t = k / (float)N * Mathf.PI * 2;
                var qi = VisorPoint(t, .96f); var qo = VisorPoint(t, 1.17f); var qm = VisorPoint(t, 1.07f);
                v.Add(Surf(qi.x, qi.y) + SurfNormal(qi.x, qi.y) * .006f);
                v.Add(Surf(qm.x, qm.y) + SurfNormal(qm.x, qm.y) * .011f);
                v.Add(Surf(qo.x, qo.y) + SurfNormal(qo.x, qo.y) * .002f);
            }
            for (int k = 0; k < N; k++)
            {
                int a = k * 3, b = a + 3;
                tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a + 1, b + 1, a + 2, a + 2, b + 1, b + 2 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals();
            FixOutward(m, Vector3.forward);
            return m;
        }

        static Mesh StrapBand(float lon0, float lon1, float y, float width, float lift)
        {
            const int N = 60;
            var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
            for (int k = 0; k <= N; k++)
            {
                float lon = Mathf.Lerp(lon0, lon1, k / (float)N);
                foreach (var dy in new[] { -width * .5f, width * .5f })
                {
                    v.Add(Surf(lon, y + dy) + SurfNormal(lon, y + dy) * lift);
                    uv.Add(new Vector2(k / (float)N * 6, dy > 0 ? 1 : 0));
                }
            }
            for (int k = 0; k < N; k++) { int a = k * 2; tri.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals();
            return m;
        }

        static void FixOutward(Mesh m, Vector3 dir)
        {
            var n = m.normals; float s = 0;
            foreach (var x in n) s += Vector3.Dot(x, dir);
            if (s >= 0) return;
            var t = m.triangles;
            for (int k = 0; k < t.Length; k += 3) { int tmp = t[k + 1]; t[k + 1] = t[k + 2]; t[k + 2] = tmp; }
            m.triangles = t; m.RecalculateNormals();
        }

        static Mesh Combine(params (Mesh mesh, Matrix4x4 m)[] parts)
        {
            var ci = parts.Select(p => new CombineInstance { mesh = p.mesh, transform = p.m }).ToArray();
            var o = new Mesh(); o.CombineMeshes(ci, true, true);
            foreach (var p in parts) Object.DestroyImmediate(p.mesh);
            return o;
        }

        // 마스크 (참고: mask3_200 + 사용자 사진 = 마개를 뺀 뒤 들었을 때의 모습)
        //  - 들었을 때: 각진 은박 후드, 어두운 넓은 직사각형 창, 왼쪽 아래(보는 사람 기준) 큰 빨간 정화통, 빨간 끈·양옆 검은 고리
        //  - 마개 장착: 정화통 앞면 노란 덮개(당김 고리) + 정화통 뒤쪽 파란 마개(아래로 늘어진 탭)
        //  - 마개 제거: 정화통 앞면 방사형 홈과 가운데 흡입구가 드러남
        //  - 착용: 1인칭이라 모델 대신 시야 변화(직사각형으로 좁아지고 아주 옅은 노란빛) → EduMaskVision
        public static string Build()
        {
            System.IO.Directory.CreateDirectory(EduMeshKit.Root + "Prefabs");
            var silver = EduMeshKit.Lit("Mask_Silver", new Color(.80f, .81f, .83f), .80f, .85f);
            EduMeshKit.DoubleSided(silver);
            var visorMat = EduMeshKit.Transparent("Mask_Visor", new Color(.22f, .21f, .17f, .78f), .97f);
            EduMeshKit.DoubleSided(visorMat);
            var rimMat = EduMeshKit.Lit("Mask_Rim", new Color(.10f, .10f, .11f), .45f, .1f);
            var rubber = EduMeshKit.Lit("Mask_Rubber", new Color(.06f, .06f, .07f), .3f);
            var red = EduMeshKit.Lit("Mask_Red", new Color(.90f, .30f, .24f), .35f);
            var redDark = EduMeshKit.Lit("Mask_RedDark", new Color(.62f, .14f, .11f), .3f);
            var strapMat = EduMeshKit.Lit("Mask_Strap", new Color(.88f, .16f, .12f), .25f);
            EduMeshKit.DoubleSided(strapMat);
            var frontCapMat = EduMeshKit.Lit("Mask_FrontCap", new Color(1f, .78f, .1f), .4f);
            var backCapMat = EduMeshKit.Lit("Mask_BackCap", new Color(.12f, .32f, .78f), .4f);
            var holeMat = EduMeshKit.Lit("Mask_CanisterOpening", new Color(.03f, .03f, .03f), .1f);

            var hood = EduMeshKit.Save(HoodMesh(), "Mask_Hood");
            var glass = EduMeshKit.Save(VisorGlass(), "Mask_Visor");
            var gasket = EduMeshKit.Save(VisorGasket(), "Mask_VisorGasket");
            var strap = EduMeshKit.Save(StrapBand(30, 330, StrapY, .022f, .010f), "Mask_Strap");
            var neck = EduMeshKit.Save(EduMeshKit.Torus(new Vector3(0, -.195f, 0), .095f, .10f, .011f, 0, 360, 40, 8), "Mask_NeckSeal");
            var dring = EduMeshKit.Save(EduMeshKit.Torus(Vector3.zero, .022f, .022f, .0032f, 0, 360, 22, 6), "Mask_DRing");
            var tabStrap = EduMeshKit.Save(EduMeshKit.Box(Vector3.zero, new Vector3(.018f, .03f, .006f)), "Mask_RingTab");

            // 정화통: 보는 사람 기준 왼쪽 아래(턱 높이), 크고 짧은 원통, 앞면 방사형 홈 + 가운데 흡입구
            const float canLon = 22f, canY = -.118f;
            var canPos = Surf(canLon, canY) - SurfNormal(canLon, canY) * .012f; // 후드에 살짝 묻히게
            var canRot = Quaternion.LookRotation(Quaternion.Euler(8, 16, 0) * Vector3.forward, Vector3.up);
            const float L = .062f, Rc = .058f;
            var canBody = EduMeshKit.Save(Combine(
                (EduMeshKit.Cylinder(new Vector3(0, 0, .0f), new Vector3(0, 0, L), Rc, 32), Matrix4x4.identity),
                (EduMeshKit.Cylinder(new Vector3(0, 0, L - .006f), new Vector3(0, 0, L + .003f), Rc - .004f, 32), Matrix4x4.identity)
            ), "Mask_Canister");
            var finParts = new List<(Mesh, Matrix4x4)>();
            for (int k = 0; k < 8; k++)
                finParts.Add((EduMeshKit.Box(new Vector3(0, .033f, 0), new Vector3(.006f, .034f, .006f)), Matrix4x4.TRS(new Vector3(0, 0, L + .004f), Quaternion.Euler(0, 0, k * 45 + 22.5f), Vector3.one)));
            finParts.Add((EduMeshKit.Torus(new Vector3(0, 0, L + .006f), .018f, .018f, .005f, 0, 360, 20, 6), Matrix4x4.identity));
            var fins = EduMeshKit.Save(Combine(finParts.ToArray()), "Mask_CanisterFins");
            var inlet = EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, 0, L + .0035f), new Vector3(0, 0, L + .0045f), .013f, 18), "Mask_CanisterInlet");
            var collar = EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, 0, -.04f), new Vector3(0, 0, .004f), .046f, 28), "Mask_CanisterCollar");
            // 마개
            var capFront = EduMeshKit.Save(Combine(
                (EduMeshKit.Cylinder(new Vector3(0, 0, -.004f), new Vector3(0, 0, .008f), Rc + .004f, 32), Matrix4x4.identity),
                (EduMeshKit.Cylinder(new Vector3(0, 0, -.016f), new Vector3(0, 0, -.004f), Rc + .004f, 32, false), Matrix4x4.identity)
            ), "Mask_CapFront");
            var tabFront = EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, -(Rc + .018f), .004f), new Vector3(.026f, .036f, .004f)), "Mask_TabFront");
            var ringFront = EduMeshKit.Save(EduMeshKit.Torus(new Vector3(0, -(Rc + .042f), .004f), .011f, .011f, .0024f, 0, 360, 14, 5), "Mask_TabRing");
            var capBack = EduMeshKit.Save(EduMeshKit.Cylinder(new Vector3(0, 0, -.006f), new Vector3(0, 0, .006f), .05f, 28), "Mask_CapBack");
            var tabBack = EduMeshKit.Save(EduMeshKit.Box(new Vector3(0, -.075f, 0), new Vector3(.026f, .06f, .004f)), "Mask_TabBack");

            var root = new GameObject("EscapeMask_Training");
            var visual = new GameObject("Visual").transform; visual.SetParent(root.transform, false);
            EduMeshKit.Part(visual, "Hood_Aluminized", hood, silver);
            EduMeshKit.Part(visual, "Visor_Window", glass, visorMat);
            EduMeshKit.Part(visual, "Visor_Gasket", gasket, rimMat);
            EduMeshKit.Part(visual, "NeckSeal", neck, rubber);
            EduMeshKit.Part(visual, "Strap_Head", strap, strapMat);
            foreach (var lon in new[] { 82f, -82f })
            {
                var n = SurfNormal(lon, StrapY);
                var side = Vector3.Cross(Vector3.up, n).normalized;
                var t = EduMeshKit.Part(visual, "Strap_RingTab", tabStrap, rubber);
                t.transform.localPosition = Surf(lon, StrapY) + n * .014f;
                t.transform.localRotation = Quaternion.LookRotation(n, Vector3.up);
                var d = EduMeshKit.Part(visual, "Strap_DRing", dring, rubber);
                d.transform.localPosition = Surf(lon, StrapY) + n * .03f + Vector3.down * .012f;
                d.transform.localRotation = Quaternion.LookRotation(side, Vector3.up) * Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, 0);
            }
            var can = new GameObject("Canister").transform; can.SetParent(root.transform, false);
            can.localPosition = canPos; can.localRotation = canRot;
            EduMeshKit.Part(can, "Collar", collar, rubber);
            EduMeshKit.Part(can, "Body", canBody, red);
            EduMeshKit.Part(can, "FrontFins", fins, redDark);
            EduMeshKit.Part(can, "Inlet", inlet, holeMat);

            var grip = new GameObject("GripPoint").transform;
            grip.SetParent(root.transform, false);
            grip.localPosition = new Vector3(0, -.03f, -.13f);
            grip.localRotation = Quaternion.Euler(0, 180, 0); // 들었을 때 창·정화통이 나를 향하게 (마개를 보며 뺄 수 있게)

            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true; body.useGravity = false; body.mass = .4f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, -.02f, .01f); box.size = new Vector3(.30f, .39f, .32f);
            var grab = root.AddComponent<XRGrabInteractable>();
            ConfigureGrab(grab, box, grip);
            var info = root.AddComponent<EduInfo>();
            info.displayName = "화재 대피용 마스크 (훈련용)";
            info.howTo = "{hand} Grip으로 들기";
            info.heldHint = "";
            info.reach = .22f;
            var mask = root.AddComponent<EscapeMask>();
            root.AddComponent<EduLock>().message = "보관함 문을 먼저 여세요.";

            Vector3 CanPt(float z) => canPos + canRot * new Vector3(0, 0, z);
            mask.frontCap = Cap(root.transform, "FrontCap", "정화통 앞마개", CanPt(L + .017f), canRot, capFront, tabFront, frontCapMat, new Vector3(0, -.025f, 0), new Vector3(.13f, .17f, .04f), grab, ringFront);
            mask.backCap = Cap(root.transform, "BackCap", "정화통 뒷마개", CanPt(-.008f), canRot, capBack, tabBack, backCapMat, new Vector3(0, -.065f, 0), new Vector3(.08f, .09f, .03f), grab, null);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return "mask prefab saved " + AssetDatabase.GetAssetPath(prefab);
        }
        public static void ConfigureGrab(XRGrabInteractable grab, Collider col, Transform attach)
        {
            grab.colliders.Clear();
            grab.colliders.Add(col);
            grab.attachTransform = attach;
            grab.useDynamicAttach = false;
            grab.throwOnDetach = false;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.selectMode = UnityEngine.XR.Interaction.Toolkit.Interactables.InteractableSelectMode.Single;
            grab.smoothPosition = false;
            grab.smoothRotation = false;
        }

        static EduPullPart Cap(Transform parent, string name, string label, Vector3 pos, Quaternion rot, Mesh disk, Mesh tab, Material mat, Vector3 colCenter, Vector3 colSize, XRGrabInteractable owner, Mesh ring)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot;
            EduMeshKit.Part(g.transform, "Disk", disk, mat);
            EduMeshKit.Part(g.transform, "PullTab", tab, mat);
            if (ring) EduMeshKit.Part(g.transform, "TabRing", ring, mat);
            var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.mass = .02f;
            var col = g.AddComponent<BoxCollider>(); col.center = colCenter; col.size = colSize;
            var grab = g.AddComponent<XRGrabInteractable>();
            ConfigureGrab(grab, col, null);
            var part = g.AddComponent<EduPullPart>();
            part.partName = label;
            part.owner = owner;
            part.pullDistance = .05f;
            part.ownerNotHeldMessage = "마스크 본체를 먼저 다른 손으로 드세요.";
            var info = g.AddComponent<EduInfo>();
            info.displayName = label;
            info.howTo = "마스크를 든 반대 손 {hand} Grip으로 잡아 당겨 빼기";
            info.reach = .12f;
            return part;
        }
    }
}
