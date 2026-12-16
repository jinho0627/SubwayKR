using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SubwayVR.Scenarios.EditorTools;
using static SubwayVR.Scenarios.EditorTools.ScenarioGeometry;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;
using K = SubwayVR.Props.PropPart.Kind;

namespace SubwayVR.Props.EditorTools
{
    /// <summary>
    /// Tools > SubwayVR > Props > Build station emergency props
    /// 서울 지하철 역사·열차 사진을 참고한 비상설비 프롭(부품 분리)과 승강장 배치 프리팹을 만든다.
    /// 모든 프롭은 원점 = 바닥(또는 벽면), 앞면 = +Z.
    /// </summary>
    public static class PropsBuilder
    {
        public const string Root = "Assets/Project_Subway/Props/";
        public const string LayoutPrefab = Root + "Prefabs/StationEmergencyProps.prefab";
        const float F = .0058f, WallFace = 20.79f;

        static Material steel, darkSteel, red, redGlow, white, beige, blueCab, lightBlue, glass, black, orange, yellow, greenGlow, silver, rubber, waterMat, towel, lampRed;

        [MenuItem("Tools/SubwayVR/Props/Build station emergency props")]
        public static string BuildAll()
        {
            if (EditorApplication.isPlaying) return "플레이 중에는 실행할 수 없습니다";
            string prevOut = ScenarioAssets.Out;
            var active = SceneManager.GetActiveScene();
            Scene work = default;
            try
            {
                ScenarioAssets.Out = Root;
                ScenarioAssets.EnsureFolders();
                work = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(work);
                Materials();
                var alarm = Save(FireAlarmPanel(), "FireAlarmPanel");
                var floor = Save(FloorGuideLight(), "FloorGuideLight");
                var supplies = Save(SuppliesCabinet(), "EmergencySuppliesCabinet");
                var aed = Save(AedStand(), "AEDStand");
                var sos = Save(SosColumn(), "SOSPhoneExtinguisherColumn");
                var poster = Save(Poster(), "FireInstructionPoster");
                Save(TrainCallPanel(), "TrainEmergencyCallPanel");
                var outlet = Save(Outlet(), "EmergencyOutlet");

                // 승강장 배치 (환경 씬 좌표). 시나리오 씬들이 이 프리팹을 함께 올린다.
                var layout = new GameObject("StationEmergencyProps").transform;
                Put(alarm, layout, new V(WallFace, F, 7.05f), -90);
                Put(supplies, layout, new V(WallFace, F, 11.6f), -90);
                Put(aed, layout, new V(WallFace, F, 13.5f), -90);
                Put(sos, layout, new V(WallFace, F, -1.4f), -90);
                Put(outlet, layout, new V(WallFace, F, -3.1f), -90);
                Put(poster, layout, new V(WallFace, F, -6.4f), -90);
                var guides = Group(layout, "Floor guide lights");
                for (float z = -8.2f; z <= 13.6f; z += 3.2f)
                {
                    if (Mathf.Abs(z - 2.543f) < 1.2f) continue;
                    Put(floor, guides, new V(19.75f, F, z), z < 2.543f ? 0 : 180);
                }
                Put(floor, guides, new V(20.35f, F, 1.6f), 90);
                Put(floor, guides, new V(20.35f, F, 3.5f), 90);
                PrefabUtility.SaveAsPrefabAsset(layout.gameObject, LayoutPrefab);
                Object.DestroyImmediate(layout.gameObject);
                AssetDatabase.SaveAssets();
                return "프롭 생성 완료";
            }
            catch (Exception e) { Debug.LogException(e); return "오류 " + e; }
            finally
            {
                ScenarioAssets.Out = prevOut;
                if (work.IsValid() && work.isLoaded)
                {
                    if (active.IsValid()) SceneManager.SetActiveScene(active);
                    EditorSceneManager.CloseScene(work, true);
                }
            }
        }

        static GameObject Save(GameObject go, string file)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(go, Root + "Prefabs/" + file + ".prefab");
            Object.DestroyImmediate(go);
            return p;
        }

        static void Put(GameObject prefab, Transform parent, V pos, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        static void Materials()
        {
            steel = ScenarioAssets.Lit("P_Stainless", new Color(.72f, .73f, .74f), .75f, .55f);
            darkSteel = ScenarioAssets.Lit("P_DarkSteel", new Color(.25f, .26f, .27f), .6f, .4f);
            red = ScenarioAssets.Lit("P_Red", new Color(.78f, .06f, .05f), 0, .5f);
            redGlow = ScenarioAssets.Lit("P_RedGlow", new Color(1, .1f, .05f), 0, .6f, 3);
            lampRed = ScenarioAssets.Lit("P_LampRed", new Color(.85f, .12f, .08f), 0, .55f);
            white = ScenarioAssets.Lit("P_White", new Color(.93f, .93f, .92f), 0, .4f);
            beige = ScenarioAssets.Lit("P_TrainBeige", new Color(.83f, .81f, .76f), 0, .35f);
            blueCab = ScenarioAssets.Lit("P_CabinetBlue", new Color(.12f, .38f, .78f), .2f, .45f);
            lightBlue = ScenarioAssets.Lit("P_CabinetLightBlue", new Color(.42f, .6f, .86f), .2f, .45f);
            var g = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project_Subway/Materials/Glass.mat");
            glass = g ? g : ScenarioAssets.Lit("P_Glass", new Color(.8f, .9f, .95f), 0, .9f);
            black = ScenarioAssets.Lit("P_Black", new Color(.05f, .05f, .05f), 0, .3f);
            orange = ScenarioAssets.Lit("P_Orange", new Color(.95f, .42f, .1f), 0, .45f);
            yellow = ScenarioAssets.Lit("P_Yellow", new Color(.98f, .78f, .08f), 0, .45f);
            greenGlow = ScenarioAssets.Lit("P_GreenGlow", new Color(.1f, .85f, .5f), 0, .5f, 2.5f);
            silver = ScenarioAssets.Lit("P_MaskPouch", new Color(.82f, .82f, .8f), .5f, .6f);
            rubber = ScenarioAssets.Lit("P_Rubber", new Color(.08f, .08f, .08f), 0, .2f);
            waterMat = ScenarioAssets.Lit("P_WaterBottle", new Color(.75f, .88f, .98f), 0, .9f);
            towel = ScenarioAssets.Lit("P_Towel", new Color(.96f, .96f, .94f), 0, .1f);
        }

        static Transform Part(Transform parent, string name, K kind, V pos, V axis, float min, float max, string note, string evt = null)
        {
            var t = Group(parent, name, pos);
            var p = t.gameObject.AddComponent<PropPart>();
            p.kind = kind; p.axis = axis; p.min = min; p.max = max; p.note = note; p.eventId = evt;
            return t;
        }

        static Transform Label(Transform p, string file, string text, Color fg, Color bg, V pos, Vector2 size, int w = 512, int h = 160, float glow = .3f, bool border = false, int font = 72, TextAnchor align = TextAnchor.MiddleCenter)
            => Panel(p, "Label " + file, ScenarioAssets.SignMaterial(file, text, fg, bg, glow, w, h, border, font, align), pos, size, V.forward);

        static Transform Disc(Transform p, string n, Material m, V center, float radius, float depth)
            => Cylinder(p, n, m, center - V.forward * depth / 2, center + V.forward * depth / 2, radius);

        // ---------------- 1. 화재 발신기함 (버튼·스피커·표시등) + 경종 ----------------
        static GameObject FireAlarmPanel()
        {
            var root = new GameObject("FireAlarmPanel").transform;
            float y = 1.25f;
            BoxMinMax(root, "Housing", steel, new V(-.33f, y - .14f, 0), new V(.33f, y + .14f, .07f), true);
            BoxMinMax(root, "Face", darkSteel, new V(-.3f, y - .115f, .07f), new V(.3f, y + .115f, .072f));
            BoxMinMax(root, "Pull handle", steel, new V(-.29f, y - .06f, .072f), new V(-.26f, y + .06f, .085f));
            var button = Part(root, "AlarmButton_Pivot", K.Button, new V(-.12f, y, .072f), V.back, 0, .008f, "누르면 화재경보 (발신기)", "fire_alarm_pressed");
            Disc(button, "Button ring", red, new V(0, 0, .012f), .085f, .024f);
            Disc(button, "Button cap", lampRed, new V(0, 0, .028f), .03f, .01f);
            var spk = Group(root, "Speaker", new V(.07f, y, .073f));
            Disc(spk, "Grille", steel, V.zero, .06f, .004f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                Disc(spk, "Hole", black, new V(Mathf.Cos(a) * .035f, Mathf.Sin(a) * .035f, .003f), .006f, .002f);
            }
            Disc(spk, "Hole", black, new V(0, 0, .003f), .006f, .002f);
            var lamp = Part(root, "IndicatorLamp", K.Lamp, new V(.22f, y, .072f), V.forward, 0, 1, "발신기 위치 표시등 (평소 점등)");
            Box(lamp, "Lamp base", lampRed, new V(0, 0, .01f), new V(.06f, .06f, .02f));
            Box(lamp, "Lamp lens", redGlow, new V(0, 0, .025f), new V(.04f, .04f, .015f));
            PointLight(lamp, "Lamp light", new V(0, 0, .08f), new Color(1, .2f, .1f), .35f, 1.2f);
            Label(root, "Alarm_Note", "화재 시 강하게 누르시오", Color.white, new Color(.7f, .05f, .05f), new V(-.12f, y - .1f, .0725f), new Vector2(.16f, .028f), 512, 90);
            // 경종 + 배관
            var bell = Part(root, "FireBell", K.Bell, new V(0, y + .55f, 0), V.forward, 0, 1, "화재 경종 (경보 시 소리)");
            Box(bell, "Bell base", red, new V(0, 0, .025f), new V(.17f, .17f, .05f));
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.name = "Bell dome"; dome.transform.SetParent(bell, false);
            dome.transform.localPosition = new V(0, 0, .055f); dome.transform.localScale = new V(.1f, .1f, .05f);
            dome.GetComponent<MeshRenderer>().sharedMaterial = steel;
            Cylinder(root, "Conduit", steel, new V(0, y + .14f, .02f), new V(0, y + .465f, .02f), .011f);
            Cylinder(root, "Conduit up", steel, new V(0, y + .635f, .02f), new V(0, 3.2f, .02f), .011f);
            return root.gameObject;
        }

        // ---------------- 2. 바닥 매립형 통로 유도등 ----------------
        static GameObject FloorGuideLight()
        {
            var root = new GameObject("FloorGuideLight").transform;
            BoxMinMax(root, "Frame", steel, new V(-.11f, -.01f, -.2f), new V(.11f, .004f, .2f));
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.name = "Lit panel";
            face.transform.SetParent(root, false);
            face.transform.localPosition = new V(0, .0045f, 0);
            face.transform.localRotation = Quaternion.Euler(90, 0, 0);
            face.transform.localScale = new V(.15f, .3f, 1);
            face.GetComponent<MeshRenderer>().sharedMaterial = ScenarioAssets.SignMaterial("FloorGuide", "↑\n\n비상구", new Color(.05f, .62f, .5f), new Color(.95f, .98f, .97f), 1.6f, 256, 512, false, 120);
            Part(root, "GuideLamp", K.Lamp, new V(0, .005f, 0), V.up, 0, 1, "평소 점등, 정전 시 비상전원. 앞(+Z)이 대피 방향");
            return root.gameObject;
        }

        // ---------------- 3. 화재 대피용품함 (마스크·호흡기·메가폰·수건·물) ----------------
        static GameObject SuppliesCabinet()
        {
            var root = new GameObject("EmergencySuppliesCabinet").transform;
            float w = 1.2f, h = 1.85f, d = .42f, hw = w / 2;
            BoxMinMax(root, "Back", lightBlue, new V(-hw, .08f, 0), new V(hw, h, .02f), true);
            BoxMinMax(root, "Side L", lightBlue, new V(-hw, .08f, 0), new V(-hw + .025f, h, d), true);
            BoxMinMax(root, "Side R", lightBlue, new V(hw - .025f, .08f, 0), new V(hw, h, d), true);
            BoxMinMax(root, "Top", lightBlue, new V(-hw, h - .025f, 0), new V(hw, h, d), true);
            BoxMinMax(root, "Plinth", blueCab, new V(-hw, 0, .02f), new V(hw, .08f, d), true);
            float[] shelves = { .1f, .55f, .93f, 1.42f };
            foreach (var sy in shelves) BoxMinMax(root, "Shelf", lightBlue, new V(-hw + .025f, sy, .02f), new V(hw - .025f, sy + .02f, d - .03f), true);
            BoxMinMax(root, "Divider", lightBlue, new V(-hw, .93f, d - .03f), new V(hw, .99f, d), true);
            Label(root, "Supplies_Header", "화재 대피용품함", Color.white, new Color(.92f, .3f, .12f), new V(0, h - .12f, d + .002f), new Vector2(.8f, .16f), 640, 128, .6f);
            Label(root, "Supplies_Use", "화재발생시 사용  Use in case of fire", Color.white, new Color(.95f, .38f, .2f), new V(-.25f, .78f, d + .016f), new Vector2(.5f, .07f), 640, 90, .5f);
            Label(root, "Supplies_Break", "비상시 이 부분에\n충격을 가하세요!", new Color(.05f, .45f, .2f), Color.white, new V(-.48f, .22f, d + .016f), new Vector2(.15f, .1f), 256, 170, .3f, true, 60);

            // 미닫이 유리문 위/아래 각 2장
            for (int row = 0; row < 2; row++)
            {
                float y0 = row == 0 ? .1f : .99f, y1 = row == 0 ? .93f : h - .25f;
                for (int i = 0; i < 2; i++)
                {
                    float x0 = i == 0 ? -hw + .03f : -.005f, zz = i == 0 ? d + .005f : d - .012f;
                    var door = Part(root, $"SlidingDoor_{(row == 0 ? "Low" : "Up")}_{(i == 0 ? "L" : "R")}", K.Slide, new V(x0, y0, zz), i == 0 ? V.right : V.left, 0, .55f, "옆으로 밀어 열기");
                    float dw = hw - .025f;
                    BoxMinMax(door, "Frame", blueCab, new V(0, 0, 0), new V(dw, y1 - y0, .012f));
                    BoxMinMax(door, "Glass", glass, new V(.03f, .03f, -.001f), new V(dw - .03f, y1 - y0 - .03f, .013f));
                    Box(door, "Lock", steel, new V(i == 0 ? dw - .03f : .03f, (y1 - y0) / 2, .014f), new V(.015f, .04f, .006f));
                }
            }

            // 내용물: 위 칸 = 화재용 마스크, 아래 칸 = 수건·물·메가폰·호흡장치
            var masks = Group(root, "SmokeMasks");
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < 6; i++)
                {
                    var m = Part(masks, $"SmokeMask_{r}_{i}", K.Grab, new V(-.48f + i * .19f, (r == 0 ? 1.44f : .95f) + .14f, .2f), V.up, 0, 0, "화재용 방연마스크 (봉투 찢고 착용)", "mask_taken");
                    Box(m, "Pouch", silver, V.zero, new V(.14f, .26f, .07f), true);
                    Box(m, "Band", orange, new V(0, .07f, .036f), new V(.141f, .03f, .002f));
                }
            var towels = Group(root, "Towels");
            for (int i = 0; i < 5; i++) Box(towels, "Towel", towel, new V(-.38f, .59f + i * .045f, .2f), new V(.3f, .04f, .28f));
            var water = Group(root, "WaterBottles");
            for (int i = 0; i < 6; i++)
            {
                var b = Part(water, "Water_" + i, K.Grab, new V(-.1f + (i % 3) * .09f, .57f, .12f + (i / 3) * .12f), V.up, 0, 0, "물 (수건 적셔서 코·입 막기)", "water_taken");
                Cylinder(b, "Bottle", waterMat, V.zero, new V(0, .22f, 0), .032f);
                Cylinder(b, "Cap", red, new V(0, .22f, 0), new V(0, .245f, 0), .014f);
            }
            var mega = Part(root, "Megaphone", K.Grab, new V(.32f, .2f, .2f), V.up, 0, 0, "메가폰 (대피 안내)", "megaphone_taken");
            Cylinder(mega, "Body", white, new V(-.12f, .08f, 0), new V(.06f, .08f, 0), .05f);
            Cylinder(mega, "Horn", white, new V(.06f, .08f, 0), new V(.16f, .08f, 0), .1f);
            Box(mega, "Grip", black, new V(-.03f, .02f, 0), new V(.03f, .1f, .03f));
            var air = Part(root, "BreathingApparatus", K.Grab, new V(.32f, .58f, .2f), V.up, 0, 0, "긴급탈출용 호흡장치 (공기호흡기)", "breathing_taken");
            Cylinder(air, "Cylinder", yellow, new V(0, 0, 0), new V(0, .3f, 0), .06f);
            Box(air, "Hood", ScenarioAssets.Lit("P_HoodOrange", new Color(1, .5f, .1f), 0, .3f), new V(.1f, .1f, 0), new V(.12f, .2f, .14f));
            var hammer = Part(root, "SafetyHammer", K.Grab, new V(hw + .02f, 1.5f, .3f), V.up, 0, 0, "비상 망치 (유리 깨기)");
            Box(hammer, "Holder", red, new V(.005f, 0, 0), new V(.02f, .22f, .06f));
            Box(hammer, "Handle", red, new V(.025f, -.02f, 0), new V(.02f, .16f, .025f));
            Box(hammer, "Head", steel, new V(.025f, .07f, 0), new V(.025f, .03f, .07f));
            return root.gameObject;
        }

        // ---------------- 4. 자동심장충격기(AED) 스탠드 + 비상용품함 ----------------
        static GameObject AedStand()
        {
            var root = new GameObject("AEDStand").transform;
            BoxMinMax(root, "Base plate", white, new V(-.24f, 0, 0), new V(.24f, .03f, .42f), true);
            BoxMinMax(root, "Column", white, new V(-.2f, .03f, .05f), new V(.2f, 1.45f, .33f), true);
            BoxMinMax(root, "Cabinet line", ScenarioAssets.Lit("P_LightGrey", new Color(.8f, .8f, .8f)), new V(-.2f, .95f, .331f), new V(.2f, .955f, .332f));
            Label(root, "AED_Title", "자동심장충격기", new Color(.15f, .15f, .15f), Color.white, new V(.03f, 1.38f, .331f), new Vector2(.28f, .05f), 512, 96, .2f);
            Label(root, "AED_Icon", "AED", Color.white, new Color(.1f, .62f, .32f), new V(-.15f, 1.38f, .331f), new Vector2(.06f, .06f), 128, 128, .5f);
            Label(root, "AED_Steps", "1 전원켜기\n2 패드부착\n3 전기충격", new Color(.1f, .45f, .25f), Color.white, new V(0, .7f, .331f), new Vector2(.3f, .3f), 300, 300, .2f, true, 48);
            // 보관함 문 (경첩: 왼쪽 세로축)
            var door = Part(root, "AEDDoor_Hinge", K.Hinge, new V(-.19f, .97f, .335f), V.up, 0, 110, "열면 경보음 (실제 AED 보관함과 동일)", "aed_opened");
            BoxMinMax(door, "Door frame", white, new V(0, 0, 0), new V(.38f, .38f, .012f));
            BoxMinMax(door, "Window", glass, new V(.04f, .05f, .002f), new V(.34f, .34f, .014f));
            Label(door, "AED_Window", "AED", Color.white, new Color(.85f, .3f, .1f), new V(.19f, .3f, .015f), new Vector2(.2f, .06f), 256, 80, .4f);
            Box(door, "Handle", steel, new V(.36f, .19f, .02f), new V(.02f, .14f, .02f));
            var unit = Part(root, "AEDUnit", K.Grab, new V(0, 1.15f, .2f), V.up, 0, 0, "자동심장충격기 본체", "aed_taken");
            Box(unit, "Body", orange, V.zero, new V(.27f, .3f, .1f), true);
            Box(unit, "Handle", black, new V(0, .17f, 0), new V(.12f, .03f, .04f));
            Disc(unit, "Button", black, new V(.06f, .02f, .052f), .025f, .006f);
            var lamp = Part(root, "AlarmLamp", K.Lamp, new V(0, 1.48f, .19f), V.up, 0, 1, "문 열면 점멸");
            Box(lamp, "Lamp", redGlow, V.zero, new V(.12f, .06f, .06f));
            // 위쪽 투명 비상용품함
            var kit = Group(root, "EmergencyKitBox", new V(0, 1.53f, .02f));
            BoxMinMax(kit, "Back", ScenarioAssets.Lit("P_KitBack", new Color(.3f, .3f, .32f)), new V(-.2f, 0, 0), new V(.2f, .5f, .02f));
            var kd = Part(kit, "KitDoor_Hinge", K.Hinge, new V(-.2f, 0, .2f), V.up, 0, 120, "비상용품함 덮개");
            BoxMinMax(kd, "Clear cover", glass, new V(0, 0, 0), new V(.4f, .5f, .012f));
            Label(kd, "Kit_Title", "비상용품함", new Color(.1f, .1f, .1f), Color.white, new V(.2f, .43f, .014f), new Vector2(.3f, .06f), 512, 100, .2f);
            BoxMinMax(kit, "Side L", glass, new V(-.2f, 0, .02f), new V(-.19f, .5f, .2f));
            BoxMinMax(kit, "Side R", glass, new V(.19f, 0, .02f), new V(.2f, .5f, .2f));
            BoxMinMax(kit, "Bottom", glass, new V(-.2f, 0, .02f), new V(.2f, .01f, .2f));
            var aid = Part(kit, "FirstAidKit", K.Grab, new V(-.06f, .1f, .1f), V.up, 0, 0, "구급함", "firstaid_taken");
            Box(aid, "Case", white, V.zero, new V(.18f, .14f, .08f));
            Box(aid, "Cross H", red, new V(0, 0, .041f), new V(.08f, .025f, .002f));
            Box(aid, "Cross V", red, new V(0, 0, .041f), new V(.025f, .08f, .002f));
            var torch = Part(kit, "Flashlight", K.Grab, new V(.1f, .06f, .1f), V.right, 0, 0, "손전등");
            Cylinder(torch, "Body", yellow, new V(-.07f, 0, 0), new V(.07f, 0, 0), .02f);
            return root.gameObject;
        }

        // ---------------- 5. SOS 비상전화 + 소화기 보관 기둥 ----------------
        static GameObject SosColumn()
        {
            var root = new GameObject("SOSPhoneExtinguisherColumn").transform;
            BoxMinMax(root, "Column", steel, new V(-.26f, 0, 0), new V(.26f, 2.1f, .2f), true);
            BoxMinMax(root, "Top band", red, new V(-.26f, 1.95f, .2f), new V(.26f, 2.1f, .205f));
            Label(root, "SOS_Top", "SOS 비상전화 · 소화기", Color.white, new Color(.78f, .06f, .05f), new V(0, 2.025f, .207f), new Vector2(.48f, .12f), 512, 128, .8f);
            // 전화함
            BoxMinMax(root, "Phone recess", darkSteel, new V(-.21f, 1.2f, .19f), new V(.21f, 1.85f, .2f));
            var pd = Part(root, "PhoneDoor_Hinge", K.Hinge, new V(-.21f, 1.2f, .205f), V.up, 0, 105, "전화함 문");
            BoxMinMax(pd, "Door", red, new V(0, 0, 0), new V(.42f, .65f, .015f));
            BoxMinMax(pd, "Window", glass, new V(.05f, .2f, .001f), new V(.37f, .55f, .016f));
            Label(pd, "SOS_Door", "SOS\n비상전화", Color.white, new Color(.78f, .06f, .05f), new V(.21f, .1f, .017f), new Vector2(.2f, .12f), 256, 160, .8f);
            var phone = Group(root, "Phone", new V(0, 1.55f, .19f));
            Box(phone, "Phone body", black, new V(0, 0, -.02f), new V(.18f, .26f, .04f));
            var handset = Part(phone, "Handset", K.Grab, new V(-.05f, 0, .02f), V.up, 0, 0, "수화기를 들면 역무실 연결", "sos_phone");
            Box(handset, "Grip", black, V.zero, new V(.05f, .2f, .04f));
            Box(handset, "Ear", black, new V(0, .1f, .02f), new V(.06f, .05f, .05f));
            Box(handset, "Mouth", black, new V(0, -.1f, .02f), new V(.06f, .05f, .05f));
            var callBtn = Part(phone, "CallButton", K.Button, new V(.05f, .05f, .002f), V.back, 0, .006f, "통화 버튼", "sos_phone");
            Disc(callBtn, "Btn", redGlow, V.zero, .018f, .01f);
            // 소화기함
            BoxMinMax(root, "Ext recess", darkSteel, new V(-.21f, .12f, .15f), new V(.21f, 1.05f, .2f));
            var ed = Part(root, "ExtinguisherDoor_Hinge", K.Hinge, new V(-.21f, .12f, .205f), V.up, 0, 110, "소화기함 문");
            BoxMinMax(ed, "Frame", steel, new V(0, 0, 0), new V(.42f, .93f, .012f));
            BoxMinMax(ed, "Glass", glass, new V(.04f, .04f, .001f), new V(.38f, .78f, .013f));
            Label(ed, "Ext_Door", "소화기", Color.white, new Color(.78f, .06f, .05f), new V(.21f, .86f, .014f), new Vector2(.22f, .07f), 256, 80, .6f);
            var ext = Part(root, "Extinguisher", K.Grab, new V(0, .16f, .09f), V.up, 0, 0, "분말소화기 3.3kg: 핀 뽑기 → 노즐 → 레버", "extinguisher_taken");
            Cylinder(ext, "Body", red, V.zero, new V(0, .5f, 0), .075f);
            Cylinder(ext, "Neck", steel, new V(0, .5f, 0), new V(0, .56f, 0), .025f);
            Box(ext, "Lever", black, new V(.03f, .59f, 0), new V(.12f, .015f, .03f));
            Box(ext, "Handle", black, new V(.02f, .55f, 0), new V(.1f, .015f, .03f));
            Cylinder(ext, "Gauge", white, new V(-.03f, .54f, .02f), new V(-.03f, .54f, .04f), .015f);
            var pin = Part(ext, "SafetyPin", K.Grab, new V(0, .565f, .03f), V.forward, 0, .06f, "안전핀 (당겨서 뽑기)", "extinguisher_pin");
            Box(pin, "Pin", yellow, V.zero, new V(.005f, .005f, .05f));
            Cylinder(ext, "Hose", rubber, new V(-.04f, .52f, 0), new V(-.08f, .2f, 0), .01f);
            var nozzle = Part(ext, "Nozzle", K.Grab, new V(-.08f, .2f, 0), V.down, 0, 0, "노즐 (불 아래쪽을 향해)");
            Cylinder(nozzle, "Tip", rubber, V.zero, new V(0, -.06f, 0), .014f);
            return root.gameObject;
        }

        // ---------------- 6. 지하철 화재 시 행동요령 포스터 ----------------
        static GameObject Poster()
        {
            var root = new GameObject("FireInstructionPoster").transform;
            BoxMinMax(root, "Frame", steel, new V(-.33f, 1.1f, 0), new V(.33f, 2.0f, .025f));
            Label(root, "Poster_Fire", "지하철 화재 시 행동요령\n\n1. 비상벨·비상인터폰으로 알리기\n2. 초기 화재는 소화기로 진화\n3. 문이 안 열리면 비상개폐장치\n4. 코와 입을 막고 자세를 낮추기\n5. 유도등을 따라 지상으로 대피\n6. 엘리베이터 이용 금지", new Color(.1f, .1f, .12f), new Color(.98f, .96f, .9f), new V(0, 1.55f, .026f), new Vector2(.6f, .84f), 600, 840, .25f, true, 44, TextAnchor.UpperLeft);
            BoxMinMax(root, "Header strip", red, new V(-.3f, 1.93f, .026f), new V(.3f, 1.97f, .028f));
            return root.gameObject;
        }

        // ---------------- 7. 열차 내 비상통화장치 패널 ----------------
        static GameObject TrainCallPanel()
        {
            var root = new GameObject("TrainEmergencyCallPanel").transform;
            BoxMinMax(root, "Panel", beige, new V(-.25f, .9f, 0), new V(.25f, 1.6f, .015f), true);
            Label(root, "Call_Info", "비상통화장치\n호출버튼을 누른 후 통화하십시오", new Color(.75f, .05f, .05f), Color.white, new V(-.07f, 1.47f, .016f), new Vector2(.22f, .09f), 440, 180, .2f, true, 48);
            BoxMinMax(root, "Call box", white, new V(-.2f, 1.0f, .015f), new V(-.06f, 1.38f, .025f));
            BoxMinMax(root, "Call box border", red, new V(-.195f, 1.005f, .0251f), new V(-.065f, 1.375f, .0255f));
            BoxMinMax(root, "Call box face", white, new V(-.19f, 1.01f, .0256f), new V(-.07f, 1.37f, .026f));
            Label(root, "Call_Button", "비상호출버튼\nEmergency Call", new Color(.75f, .05f, .05f), Color.white, new V(-.13f, 1.12f, .0262f), new Vector2(.11f, .05f), 300, 140, .2f, false, 44);
            var mic = Group(root, "Mic grille", new V(-.13f, 1.27f, .026f));
            Box(mic, "Grille", steel, V.zero, new V(.05f, .05f, .003f));
            var btn = Part(root, "CallButton", K.Button, new V(-.13f, 1.05f, .026f), V.back, 0, .005f, "누르면 기관사·관제와 통화 연결", "intercom_called");
            Disc(btn, "Ring", steel, new V(0, 0, .004f), .018f, .008f);
            Disc(btn, "Button", yellow, new V(0, 0, .009f), .011f, .006f);
            Label(root, "Call_SOS", "SOS", Color.white, new Color(.82f, .1f, .1f), new V(.04f, 1.27f, .016f), new Vector2(.09f, .09f), 160, 160, .5f);
            Label(root, "Call_Ext", "소화기", Color.white, new Color(.82f, .1f, .1f), new V(.04f, 1.12f, .016f), new Vector2(.09f, .09f), 160, 160, .5f);
            Label(root, "Call_ExtHow", "소화기 사용법\n① 핀 뽑기 ② 노즐 ③ 레버", new Color(.75f, .05f, .05f), new Color(1, .98f, .9f), new V(.16f, 1.12f, .016f), new Vector2(.14f, .08f), 300, 170, .2f, true, 40);
            var spk = Group(root, "Speaker", new V(.17f, 1.5f, .016f));
            Disc(spk, "Rim", white, V.zero, .055f, .006f);
            Disc(spk, "Cone", black, new V(0, 0, .002f), .042f, .006f);
            return root.gameObject;
        }

        // ---------------- 8. 비상콘센트 ----------------
        static GameObject Outlet()
        {
            var root = new GameObject("EmergencyOutlet").transform;
            float y = .55f;
            BoxMinMax(root, "Box", ScenarioAssets.Lit("P_OutletGrey", new Color(.62f, .64f, .66f), .3f, .4f), new V(-.2f, y, 0), new V(.2f, y + .5f, .14f), true);
            BoxMinMax(root, "Inside", darkSteel, new V(-.18f, y + .02f, .13f), new V(.18f, y + .48f, .135f));
            for (int i = 0; i < 2; i++)
            {
                var s = Group(root, "Socket " + (i + 1), new V(-.07f + i * .14f, y + .2f, .135f));
                Disc(s, "Plate", white, V.zero, .04f, .01f);
                Box(s, "Pin L", black, new V(-.012f, 0, .006f), new V(.006f, .006f, .002f));
                Box(s, "Pin R", black, new V(.012f, 0, .006f), new V(.006f, .006f, .002f));
            }
            var brk = Part(root, "Breaker", K.Switch, new V(0, y + .38f, .135f), V.right, -20, 20, "누전차단기 레버");
            Box(brk, "Body", white, new V(0, 0, .01f), new V(.12f, .07f, .02f));
            Box(brk, "Lever", black, new V(0, 0, .025f), new V(.02f, .03f, .012f));
            var door = Part(root, "OutletDoor_Hinge", K.Hinge, new V(-.2f, y, .14f), V.up, 0, 110, "비상콘센트함 문 (소방대 전원)");
            BoxMinMax(door, "Door", ScenarioAssets.Lit("P_OutletGrey", new Color(.62f, .64f, .66f), .3f, .4f), new V(0, 0, 0), new V(.4f, .5f, .015f));
            Label(door, "Outlet_Label", "비상콘센트", Color.white, new Color(.78f, .06f, .05f), new V(.2f, .38f, .016f), new Vector2(.28f, .07f), 384, 96, .5f);
            Box(door, "Handle", steel, new V(.37f, .25f, .025f), new V(.02f, .1f, .02f));
            var lamp = Part(root, "PowerLamp", K.Lamp, new V(.13f, y + .45f, .155f), V.forward, 0, 1, "전원 표시등");
            Disc(lamp, "Lamp", redGlow, V.zero, .012f, .008f);
            return root.gameObject;
        }
    }
}
