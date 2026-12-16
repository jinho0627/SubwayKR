# 화재 시나리오 (연기 / 작은 불 / 큰불 + 터널 대피)

## 씬 구성 방식
환경(열차·승강장)은 **공통 씬 하나**로 두고, 시나리오마다 **가벼운 오버레이 씬**을 따로 만든다.

| 씬 | 내용 |
|---|---|
| `Scenes/Escape_Basic.unity` (없으면 `Subway_Environment_Revision.unity`) | 공통 환경 + VR 리그 + 기본 탈출 흐름 |
| `Scenarios/Scenes/Scenario_01_Smoke.unity` | 연기로 시야 차단 |
| `Scenarios/Scenes/Scenario_02_SmallFire.unity` | 객실 안 작은 불 (소화기 초기 진화 가능) |
| `Scenarios/Scenes/Scenario_03_LargeFire_Tunnel.unity` | 큰불, 출구 계단 막힘 → 승강장 끝 비상문 → 선로 옆 대피로 → 연결통로 → 안전구역 |

시나리오 씬을 열고 Play 하면 `ScenarioManager` 가 공통 환경 씬을 Additive 로 불러온다.
환경을 고치면 세 시나리오에 모두 바로 반영되고, 시나리오 씬에는 위험요소·구역·설정만 들어 있어서
여러 사람이 동시에 작업해도 씬 충돌이 적다.

## 생성 방법
`Tools > SubwayVR > Scenarios > Build all (prefabs + scenes)`
프롭(`Assets/Project_Subway/Props`), 연기·불 프리팹, 터널 구간, 시나리오 설정 3종, 씬 3개를 다시 만든다.
현재 열려 있는 씬은 건드리지 않는다. 미리보기: `Tools > SubwayVR > Scenarios > Capture previews` → `Scenario_Preview/`.

## 구성 요소
- `ScenarioDefinition` (Definitions/*.asset): 브리핑, 연기 농도(서 있을 때/낮췄을 때), 정전, 경보, 안내방송 자막, 목표 목록, 환경에서 숨길 오브젝트
- `ScenarioManager`: 환경 로드, 안개·조명·경보 적용, 연기 노출도, 목표 진행, 성공/실패
- `SmokeVolume`: 상자 영역 연기. 머리 높이가 낮으면 시야가 넓어짐 (자세 낮추기 학습)
- `FireHazard`: 불. `ApplyExtinguisher(양)` 으로 진화, 가까이 가면 열 경고/실패
- `ScenarioZone` / `ScenarioLookTarget`: 위치 도착·바라보기 → 이벤트
- `ScenarioHUD`: 머리 앞 안내 패널 (목표, 경고, 안내방송 자막, 결과)
- `EscapeFlowLink`: 기본 탈출 흐름(EscapeFlowManager) 단계를 시나리오 이벤트로 연결

## 다른 기능에서 이벤트 보내기
```csharp
SubwayVR.Scenarios.ScenarioEvents.Raise(SubwayVR.Scenarios.ScenarioEvents.IntercomCalled);
fireHazard.ApplyExtinguisher(Time.deltaTime); // 소화기 분사 중 매 프레임
```
표준 id: `crouched, emergency_cock, train_door_open, screen_door_open, lamp_taken, lamp_on, intercom_called, fire_out, reached_platform, reached_exit, reached_track, reached_safe_zone`

## PC 테스트 키 (헤드셋 없을 때)
WASD 이동 · 마우스 우클릭 드래그 시점 · C/Ctrl 자세 낮추기 · Shift 달리기 · Space 브리핑 건너뛰기 ·
F 가까운 불에 소화기 분사 · E 현재 목표 강제 완료 · R 다시 시작 · N 다음 시나리오 · 1/2/3 시나리오 선택
