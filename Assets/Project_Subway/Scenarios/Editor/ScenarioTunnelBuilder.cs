using UnityEngine;
using static SubwayVR.Scenarios.EditorTools.ScenarioGeometry;
using V = UnityEngine.Vector3;

namespace SubwayVR.Scenarios.EditorTools
{
    /// <summary>
    /// 큰불 시나리오용: 승강장 끝 비상문 + 선로 대피 계단 + 터널 연장 + 측면 대피로 + 연결통로 + 안전구역.
    /// 좌표는 환경 씬(Subway_Environment / _Revision)의 월드 좌표에 맞춘 값.
    /// </summary>
    static class ScenarioTunnelBuilder
    {
        // 환경 씬 기준 상수 (HanseongStation 생성 스크립트 값)
        public const float F = .0058f;           // 승강장 바닥 높이
        public const float X0 = 13.265f;          // 선로 중심 x
        public const float Center = 2.543f;       // 승강장 중심 z
        public const float TB = F - 1.259f;       // 도상(선로 바닥) 윗면
        public const float WY = TB + .25f;        // 측면 대피로 윗면
        public const float GateZ = Center + 12.02f; // 승강장 끝벽 z
        public const float Z1 = 35.2f, Z2 = 84f;  // 연장 터널 구간
        public const float DoorZ = 62f;           // 연결통로(비상구) 위치
        public const float WallX = X0 + 3.09f;    // 오른쪽(승강장 쪽) 터널 벽
        public const float WalkMinX = 15.36f, WalkMaxX = 16.22f;
        const float RoomMinX = 22.4f, RoomMaxX = 28.4f;

        static Material concrete, rail, steel, slate, dark, lamp, tile, paving, green, guide, white, red, yellow, ink;
        static Material signExit, signGateWarn, signSafe, signSafeSmall, signDetour, signDoor, signPassage;

        static void LoadMaterials()
        {
            concrete = ScenarioAssets.Env("Concrete", new Color(.55f, .55f, .53f));
            rail = ScenarioAssets.Env("Rail", new Color(.3f, .3f, .3f));
            steel = ScenarioAssets.Env("Steel", new Color(.7f, .72f, .74f));
            slate = ScenarioAssets.Env("Slate", new Color(.25f, .26f, .28f));
            dark = ScenarioAssets.Env("Dark", new Color(.05f, .05f, .05f));
            lamp = ScenarioAssets.Env("Lamp", new Color(1, 1, .95f));
            tile = ScenarioAssets.Env("Tile", new Color(.9f, .9f, .88f));
            paving = ScenarioAssets.Env("Paving", new Color(.6f, .6f, .58f));
            ink = ScenarioAssets.Env("Ink", new Color(.12f, .14f, .17f));
            green = ScenarioAssets.Lit("M_SafeGreen", new Color(.1f, .62f, .32f), 0, .3f);
            guide = ScenarioAssets.Lit("M_GuideLight", new Color(.25f, 1f, .45f), 0, .5f, 3.2f);
            white = ScenarioAssets.Lit("M_RoomWhite", new Color(.86f, .88f, .86f), 0, .25f);
            red = ScenarioAssets.Lit("M_WarnRed", new Color(.85f, .1f, .08f), 0, .4f, 1.5f);
            yellow = ScenarioAssets.Lit("M_SafetyYellow", new Color(.95f, .78f, .1f), 0, .35f);

            var gText = Color.white;
            var gBack = new Color(.05f, .55f, .26f);
            signExit = ScenarioAssets.SignMaterial("Exit_Passage", "비상구  대피통로", gText, gBack, 1.6f);
            signDoor = ScenarioAssets.SignMaterial("Gate_Exit", "비상구 · 선로 대피통로", gText, gBack, 1.6f, 640, 160);
            signGateWarn = ScenarioAssets.SignMaterial("Gate_Warning", "관계자 외 출입금지\n(화재 등 비상시 대피통로)", new Color(.8f, .05f, .05f), Color.white, .4f, 512, 220, true);
            signSafe = ScenarioAssets.SignMaterial("SafeZone", "안전구역 · 대피 완료", gText, gBack, 1.3f, 768, 180);
            signSafeSmall = ScenarioAssets.SignMaterial("SafeZone_Info", "이곳에서 구조대를 기다리세요\n119 · 역무실 연락", new Color(.1f, .2f, .3f), Color.white, .3f, 512, 200, true);
            signPassage = ScenarioAssets.SignMaterial("Passage_Arrow", "안전구역  →", gText, gBack, 1.4f);
            signDetour = ScenarioAssets.SignMaterial("Detour_Board", "출구 계단 화재!\n←  승강장 끝 비상통로로 대피", Color.white, new Color(.75f, .06f, .05f), 1.2f, 640, 260);
        }

        /// <summary>승강장 끝 비상문 + 선로로 내려가는 계단 (환경의 'End wall' 을 숨기고 대체).</summary>
        public static GameObject PlatformEndGate()
        {
            LoadMaterials();
            var root = new GameObject("PlatformEndGate").transform;
            float z = GateZ, th = .125f, top = F + 3.5f;
            const float doorMin = 15.3f, doorMax = 16.3f, doorTop = 2.2f;
            var wall = Group(root, "EndWall_WithDoor");
            BoxMinMax(wall, "Wall left", tile, new V(14.95f, F, z - th / 2), new V(doorMin, top, z + th / 2), true);
            BoxMinMax(wall, "Wall right", tile, new V(doorMax, F, z - th / 2), new V(20.89f, top, z + th / 2), true);
            BoxMinMax(wall, "Lintel", tile, new V(doorMin, F + doorTop, z - th / 2), new V(doorMax, top, z + th / 2), true);
            BoxMinMax(wall, "End band", ink, new V(doorMax, F + .632f, z - .083f), new V(20.89f, F + .85f, z - .06f));
            BoxMinMax(wall, "Route band", ScenarioAssets.Env("Orange", new Color(1, .5f, .1f)), new V(doorMax, F + .862f, z - .084f), new V(20.89f, F + .907f, z - .06f));
            // 문틀
            BoxMinMax(wall, "Frame L", steel, new V(doorMin - .05f, F, z - .09f), new V(doorMin + .01f, F + doorTop + .05f, z + .09f));
            BoxMinMax(wall, "Frame R", steel, new V(doorMax - .01f, F, z - .09f), new V(doorMax + .05f, F + doorTop + .05f, z + .09f));
            BoxMinMax(wall, "Frame T", steel, new V(doorMin - .05f, F + doorTop, z - .09f), new V(doorMax + .05f, F + doorTop + .06f, z + .09f));
            // 열린 방화문 (나중에 상호작용으로 바꿀 수 있게 피벗 분리)
            var hinge = Group(root, "DoorHinge", new V(doorMax - .02f, F, z - .07f), -95);
            Box(hinge, "DoorLeaf", ScenarioAssets.Lit("M_FireDoor", new Color(.55f, .57f, .6f), .4f, .45f), new V(-.49f, doorTop / 2, 0), new V(.96f, doorTop - .04f, .05f), true);
            Box(hinge, "PushBar", steel, new V(-.5f, 1.0f, -.05f), new V(.8f, .05f, .05f));
            // 표지
            Panel(root, "Sign exit", signDoor, new V((doorMin + doorMax) / 2, F + doorTop + .3f, z - .075f), new Vector2(1.2f, .3f), V.back);
            Panel(root, "Sign warning", signGateWarn, new V(doorMax + .55f, F + 1.5f, z - .075f), new Vector2(.7f, .3f), V.back);
            var gl = PointLight(root, "Exit sign glow", new V((doorMin + doorMax) / 2, F + doorTop + .25f, z - .4f), new Color(.4f, 1, .55f), .8f, 2.5f);
            gl.gameObject.AddComponent<EmergencyLightMarker>();

            // 계단: 승강장 높이 → 측면 대피로 높이
            var st = Group(root, "Stairs to track");
            BoxMinMax(st, "Landing", paving, new V(WalkMinX - .05f, F - .3f, z + th / 2), new V(WalkMaxX, F, 15.1f), true);
            const int steps = 7;
            float rise = (F - WY) / steps, run = .28f;
            for (int i = 1; i <= steps; i++)
            {
                float z0 = 15.1f + (i - 1) * run, y = F - i * rise;
                BoxMinMax(st, "Step " + i, concrete, new V(WalkMinX - .05f, TB - .1f, z0), new V(WalkMaxX, y, z0 + run), true);
                BoxMinMax(st, "Nosing " + i, yellow, new V(WalkMinX - .05f, y - .005f, z0), new V(WalkMaxX, y + .004f, z0 + .05f));
            }
            // 난간 (선로 쪽)
            float hx = WalkMinX - .02f;
            for (int i = 0; i <= 3; i++)
            {
                float zz = 14.75f + i * .8f;
                float floorAt = zz < 15.1f ? F : F - Mathf.Clamp((zz - 15.1f) / run + 1, 0, steps) * rise;
                Cylinder(st, "Post", steel, new V(hx, floorAt, zz), new V(hx, floorAt + 1, zz), .022f);
            }
            Cylinder(st, "Rail", steel, new V(hx, F + 1, 14.75f), new V(hx, WY + 1, 17.1f), .025f);
            Combine(st, "GateStairs");
            var sl = PointLight(root, "Stair emergency light", new V(15.8f, F + 2f, 15.6f), new Color(1, .95f, .85f), 1.2f, 4);
            sl.gameObject.AddComponent<EmergencyLightMarker>();
            return root.gameObject;
        }

        /// <summary>승강장 안내판 (출구 계단 화재 → 승강장 끝으로).</summary>
        public static GameObject DetourBoard()
        {
            LoadMaterials();
            var root = new GameObject("DetourBoard").transform;
            Box(root, "Stand foot", steel, new V(0, .02f, 0), new V(.6f, .04f, .4f));
            Cylinder(root, "Pole", steel, new V(0, 0, 0), new V(0, 1.45f, 0), .025f);
            Box(root, "Board back", ink, new V(.012f, 1.75f, 0), new V(.02f, .64f, 1.06f));
            Panel(root, "Board", signDetour, new V(-.005f, 1.75f, 0), new Vector2(1.0f, .6f), V.left);
            var beacon = Box(root, "Beacon", red, new V(0, 2.12f, 0), new V(.08f, .1f, .08f));
            var bl = PointLight(beacon, "Beacon light", V.zero, new Color(1, .15f, .1f), 1.5f, 3);
            var f = bl.gameObject.AddComponent<FlickerLight>(); f.baseIntensity = 1.5f; f.speed = 3; f.depth = 1;
            bl.gameObject.AddComponent<EmergencyLightMarker>();
            return root.gameObject;
        }

        /// <summary>터널 연장 + 측면 대피로 + 유도등 + 연결통로 + 안전구역.</summary>
        public static GameObject Tunnel()
        {
            LoadMaterials();
            var root = new GameObject("TunnelEscapeRoute").transform;
            root.gameObject.AddComponent<EmergencyLightMarker>(); // 터널 조명은 비상전원으로 유지


            // --- 연장 구간 구조 ---
            var shell = Group(root, "Tunnel extension");
            BoxMinMax(shell, "Track bed", concrete, new V(X0 - 3.31f, TB - .29f, Z1), new V(X0 + 3.31f, TB, Z2), true);
            BoxMinMax(shell, "Left wall", concrete, new V(X0 - 3.2f, TB - .15f, Z1), new V(X0 - 2.98f, F + 4.3f, Z2), true);
            BoxMinMax(shell, "Right wall A", concrete, new V(WallX - .11f, TB - .15f, Z1), new V(WallX + .12f, F + 4.3f, DoorZ - .6f), true);
            BoxMinMax(shell, "Right wall B", concrete, new V(WallX - .11f, TB - .15f, DoorZ + .6f), new V(WallX + .12f, F + 4.3f, Z2), true);
            BoxMinMax(shell, "Right lintel", concrete, new V(WallX - .11f, WY + 2.2f, DoorZ - .6f), new V(WallX + .12f, F + 4.3f, DoorZ + .6f), true);
            BoxMinMax(shell, "Soffit", ScenarioAssets.Env("Seal", new Color(.2f, .2f, .2f)), new V(X0 - 3.2f, F + 4.05f, Z1), new V(X0 + 3.2f, F + 4.3f, Z2), true);
            BoxMinMax(shell, "Far end", dark, new V(X0 - 3.2f, TB - .2f, Z2), new V(X0 + 3.2f, F + 4.3f, Z2 + .25f), true);

            var deco = Group(root, "Tunnel details");
            foreach (float s in new[] { -1f, 1f })
            {
                BoxMinMax(deco, "Rail", steel, new V(X0 + s * .72f - .04f, TB + .32f, Z1), new V(X0 + s * .72f + .04f, TB + .37f, Z2));
                BoxMinMax(deco, "Rail web", slate, new V(X0 + s * .72f - .025f, TB + .2f, Z1), new V(X0 + s * .72f + .025f, TB + .32f, Z2));
            }
            for (float z = Z1 + .3f; z < Z2; z += .68f)
                Box(deco, "Tie", rail, new V(X0, TB + .1f, z), new V(2.48f, .19f, .217f));
            for (float z = Z1 + 2; z < Z2; z += 6)
            {
                BoxMinMax(deco, "Portal header", slate, new V(X0 - 3.0f, F + 3.6f, z - .18f), new V(X0 + 3.0f, F + 4.05f, z + .18f));
                if (Mathf.Abs(z - DoorZ) > 1)
                    BoxMinMax(deco, "Portal jamb R", slate, new V(WallX - .3f, WY + 1.4f, z - .2f), new V(WallX - .1f, F + 3.6f, z + .2f));
                BoxMinMax(deco, "Portal jamb L", slate, new V(X0 - 2.98f, TB, z - .2f), new V(X0 - 2.78f, F + 3.6f, z + .2f));
            }
            for (int i = 0; i < 4; i++)
                BoxMinMax(deco, "Cable conduit", slate, new V(X0 - 2.98f, F + .63f + i * .139f - .04f, Z1), new V(X0 - 2.9f, F + .63f + i * .139f + .04f, Z2));
            Combine(deco, "TunnelDetails");

            // 작업등 (왼쪽 벽)
            var lights = Group(root, "Maintenance lights");
            for (float z = Z1 + 4; z < Z2; z += 7.6f)
            {
                Box(lights, "Housing", rail, new V(X0 - 2.95f, F + 1.68f, z), new V(.15f, .17f, .77f));
                Box(lights, "Diffuser", lamp, new V(X0 - 2.87f, F + 1.68f, z), new V(.03f, .1f, .66f));
                PointLight(lights, "Tunnel light", new V(X0 - 2.55f, F + 1.63f, z), new Color(.86f, .94f, 1f), 1.4f, 5.5f);
            }

            // --- 측면 대피로 (승강장 끝 계단 아래 ~ 연장 구간 끝) ---
            var walk = Group(root, "Side walkway");
            BoxMinMax(walk, "Walkway", paving, new V(WalkMinX, TB, 17.05f), new V(WalkMaxX + .02f, WY, Z2), true);
            BoxMinMax(walk, "Walkway edge", yellow, new V(WalkMinX, WY - .002f, 17.05f), new V(WalkMinX + .08f, WY + .003f, Z2));
            float hx = WalkMinX + .03f;
            for (float z = 17.3f; z < Z2; z += 2.5f)
                Cylinder(walk, "Post", steel, new V(hx, WY, z), new V(hx, WY + 1.0f, z), .02f);
            Cylinder(walk, "Handrail A", steel, new V(hx, WY + 1.0f, 17.1f), new V(hx, WY + 1.0f, DoorZ - 1.2f), .022f);
            Cylinder(walk, "Handrail B", steel, new V(hx, WY + 1.0f, DoorZ + 1.2f), new V(hx, WY + 1.0f, Z2 - .3f), .022f);
            Combine(walk, "Walkway");

            // --- 유도등 + 거리 표지 (오른쪽 벽, 대피로에서 보이도록) ---
            var signs = Group(root, "Guide lights");
            for (float z = 19; z < Z2 - 1; z += 4)
            {
                if (Mathf.Abs(z - DoorZ) < 1.5f) continue;
                var g = Box(signs, "Guide light", guide, new V(WalkMaxX - .01f, WY + .45f, z), new V(.03f, .12f, .36f));
                if (((int)z) % 12 == 3) PointLight(g, "glow", new V(-3, 0, 0), new Color(.4f, 1, .5f), .5f, 1.8f);
            }
            for (float z = 20; z < Z2 - 2; z += 10)
            {
                if (Mathf.Abs(z - DoorZ) < 3) continue;
                int dist = Mathf.RoundToInt(Mathf.Abs(DoorZ - z));
                // 대피로에서 오른쪽 벽을 보면 +z 가 왼쪽이다
                string arrow = z < DoorZ ? "←" : "→";
                var m = ScenarioAssets.SignMaterial("Tunnel_" + (z < DoorZ ? "L" : "R") + dist, z < DoorZ ? $"{arrow}  비상구 {dist}m" : $"비상구 {dist}m  {arrow}", Color.white, new Color(.05f, .55f, .26f), 1.6f, 512, 128);
                Panel(signs, "Distance sign " + dist, m, new V(WalkMaxX - .02f, WY + 1.25f, z), new Vector2(.75f, .19f), V.left);
            }

            // --- 연결통로 (비상구) ---
            var passage = Group(root, "Cross passage");
            float pMin = DoorZ - .9f, pMax = DoorZ + .9f, pTop = WY + 2.6f;
            BoxMinMax(passage, "Floor", paving, new V(WallX - .11f, WY - .3f, DoorZ - .6f), new V(RoomMinX, WY, DoorZ + .6f), true);
            BoxMinMax(passage, "Floor wide", paving, new V(WallX + .12f, WY - .3f, pMin), new V(RoomMinX, WY, pMax), true);
            BoxMinMax(passage, "Wall S", white, new V(WallX + .12f, WY, pMin - .15f), new V(RoomMinX, pTop, pMin), true);
            BoxMinMax(passage, "Wall N", white, new V(WallX + .12f, WY, pMax), new V(RoomMinX, pTop, pMax + .15f), true);
            BoxMinMax(passage, "Ceiling", white, new V(WallX + .12f, pTop, pMin - .15f), new V(RoomMinX, pTop + .15f, pMax + .15f), true);
            BoxMinMax(passage, "Green floor line", green, new V(WallX + .3f, WY, DoorZ - .12f), new V(RoomMinX, WY + .004f, DoorZ + .12f));
            // 문틀 + 열린 방화문
            BoxMinMax(passage, "Door frame T", steel, new V(WallX - .14f, WY + 2.2f, DoorZ - .66f), new V(WallX - .1f, WY + 2.28f, DoorZ + .66f));
            var hinge = Group(passage, "DoorHinge", new V(WallX + .14f, WY, DoorZ + .66f), 0);
            Box(hinge, "DoorLeaf", ScenarioAssets.Lit("M_FireDoor", new Color(.55f, .57f, .6f), .4f, .45f), new V(.57f, 1.1f, 0), new V(1.14f, 2.16f, .05f), true);
            Panel(passage, "Exit sign tunnel", signExit, new V(WallX - .13f, WY + 2.5f, DoorZ), new Vector2(.9f, .28f), V.left);
            PointLight(passage, "Exit glow", new V(WallX - .6f, WY + 2.3f, DoorZ), new Color(.4f, 1, .55f), 1.6f, 4);
            PointLight(passage, "Passage light", new V(19.5f, pTop - .2f, DoorZ), Color.white, 1.6f, 5);
            Panel(passage, "Passage arrow", signPassage, new V(19.4f, WY + 1.6f, pMin + .01f), new Vector2(.8f, .25f), V.forward);

            // --- 안전구역 ---
            var room = Group(root, "SafeZone room");
            float rMinZ = DoorZ - 4, rMaxZ = DoorZ + 4, rTop = WY + 3.0f;
            BoxMinMax(room, "Floor", paving, new V(RoomMinX, WY - .3f, rMinZ), new V(RoomMaxX, WY, rMaxZ), true);
            BoxMinMax(room, "Ceiling", white, new V(RoomMinX, rTop, rMinZ), new V(RoomMaxX, rTop + .15f, rMaxZ), true);
            BoxMinMax(room, "Wall back", white, new V(RoomMaxX, WY, rMinZ), new V(RoomMaxX + .15f, rTop, rMaxZ), true);
            BoxMinMax(room, "Wall S", white, new V(RoomMinX, WY, rMinZ - .15f), new V(RoomMaxX, rTop, rMinZ), true);
            BoxMinMax(room, "Wall N", white, new V(RoomMinX, WY, rMaxZ), new V(RoomMaxX, rTop, rMaxZ + .15f), true);
            BoxMinMax(room, "Wall front A", white, new V(RoomMinX - .15f, WY, rMinZ), new V(RoomMinX, rTop, pMin), true);
            BoxMinMax(room, "Wall front B", white, new V(RoomMinX - .15f, WY, pMax), new V(RoomMinX, rTop, rMaxZ), true);
            BoxMinMax(room, "Wall front top", white, new V(RoomMinX - .15f, pTop, pMin), new V(RoomMinX, rTop, pMax), true);
            BoxMinMax(room, "Green band", green, new V(RoomMaxX - .01f, WY + .9f, rMinZ), new V(RoomMaxX, WY + 1.05f, rMaxZ));
            BoxMinMax(room, "Assembly mark", green, new V(24.2f, WY, DoorZ - 1.6f), new V(27.2f, WY + .005f, DoorZ + 1.6f));
            Panel(room, "Safe sign", signSafe, new V(RoomMaxX - .02f, WY + 2.2f, DoorZ), new Vector2(2.4f, .56f), V.left);
            Panel(room, "Info sign", signSafeSmall, new V(RoomMaxX - .02f, WY + 1.45f, DoorZ), new Vector2(1.2f, .47f), V.left);
            // 벤치·구호물품
            for (int i = -1; i <= 1; i += 2)
            {
                float bz = DoorZ + i * 3.3f;
                Box(room, "Bench seat", ScenarioAssets.Lit("M_Bench", new Color(.35f, .4f, .48f), .2f, .4f), new V(25.4f, WY + .45f, bz), new V(3.2f, .06f, .45f), true);
                Box(room, "Bench leg", steel, new V(24.2f, WY + .22f, bz), new V(.06f, .44f, .4f));
                Box(room, "Bench leg", steel, new V(26.6f, WY + .22f, bz), new V(.06f, .44f, .4f));
            }
            Box(room, "Relief box", ScenarioAssets.Lit("M_ReliefBox", new Color(.85f, .55f, .15f), 0, .3f), new V(27.9f, WY + .35f, DoorZ + 2.6f), new V(.6f, .7f, .9f), true);
            Box(room, "First aid", ScenarioAssets.Lit("M_FirstAid", new Color(.95f, .95f, .95f), 0, .4f), new V(28.3f, WY + 1.4f, DoorZ - 2.4f), new V(.12f, .4f, .5f));
            Box(room, "First aid cross H", red, new V(28.23f, WY + 1.4f, DoorZ - 2.4f), new V(.02f, .08f, .26f));
            Box(room, "First aid cross V", red, new V(28.23f, WY + 1.4f, DoorZ - 2.4f), new V(.02f, .26f, .08f));
            PointLight(room, "Room light A", new V(25.4f, rTop - .3f, DoorZ - 2), new Color(1, .98f, .94f), 2.4f, 7);
            PointLight(room, "Room light B", new V(25.4f, rTop - .3f, DoorZ + 2), new Color(1, .98f, .94f), 2.4f, 7);
            for (int i = 0; i < 2; i++)
                Box(room, "Ceiling panel", lamp, new V(25.4f, rTop - .01f, DoorZ - 2 + i * 4), new V(1.2f, .02f, .6f));

            var zone = new GameObject("SafeZoneTrigger").AddComponent<ScenarioZone>();
            zone.transform.SetParent(room, false);
            zone.transform.localPosition = new V((RoomMinX + RoomMaxX) / 2, WY + 1.5f, DoorZ);
            zone.size = new V(RoomMaxX - RoomMinX - .3f, 3, rMaxZ - rMinZ - .3f);
            zone.eventId = ScenarioEvents.ReachedSafeZone;
            return root.gameObject;
        }
    }
}
