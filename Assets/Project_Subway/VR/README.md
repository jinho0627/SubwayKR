# VR 기본 탈출 흐름 (Escape_Basic)

## 실행
- 씬: `Assets/Project_Subway/Scenes/Escape_Basic.unity` (빌드 설정 0번)
- 헤드셋 없이: 플레이하면 XR Interaction Simulator가 자동으로 켜짐 (마우스/키보드로 머리·컨트롤러 조작)
- Quest Link: Meta Horizon Link 실행 → Quest 연결 → 플레이. OpenXR(PC/Android)과 Oculus Touch·Quest Touch Plus/Pro 프로필이 켜져 있음
- 테스트 키: **F6** 현재 단계 강제 진행, **F7** 다시 시작
- 메뉴: Tools > SubwayVR > 플레이 중: 다음 단계로 강제 진행 (Ctrl+Shift+N)

## 흐름
1. 열차 안에서 시작 (출입문 3곳에 하부 콕크·상부 핸들 각각 있음, **아무 장치나 하나만** 조작하면 됨)
2. 덮개 잡고 들어올리기 (60° 이상) → 손잡이 잡고 돌리기 (75° 이상, 좌우 어느 방향이든)
3. 해당 출입문 틈을 잡고 옆으로 밀기 (25% 이상 밀면 끝까지 자동으로 열림)
4. 바로 앞 스크린도어도 잡고 밀어서 열기 → 이때부터 승강장 쪽 텔레포트 가능
5. 승강장 진입 → 맞은편 벽 비상조명등함 아크릴 덮개 들어올리기
6. 조명등 잡기(그립) → 쥔 채로 트리거 → 불 켜짐
   (조명등 3개 모두 각각 꺼내서 켜고 끌 수 있음)
7. '나가는 곳' 계단 위 도착 → 대피 성공, 소요 시간과 수행 기록 표시

## 구성 요소 (Scripts)
| 스크립트 | 역할 |
|---|---|
| `PivotGrabInteractable` | 회전 중심(Pivot)에 붙여 잡고 돌리는 부품. 덮개/레버/핸들/조명등함 덮개 공통. 각도 제한·완료 각도·선행 조건(requires) |
| `SlidingDoor` | 좌우 미닫이문 (열차문, 스크린도어). 잠금 해제 후 손으로 밀어서 개방 |
| `EmergencyDoorDevice` | 출입문별 비상개방장치(하부/상부). 손잡이 완료 → 열차문 잠금 해제 |
| `EmergencyLamp` | 휴대용 비상조명등. 함 덮개가 열려야 잡을 수 있음, 트리거로 Spot Light 켜기 |
| `EscapeZone` | 머리 위치로 영역 도착 판정 (승강장, 계단 위) |
| `EscapeFlowManager` | 단계 진행, 머리 앞 안내 패널(showHud), 목표 표시 구슬(showMarker), 결과 기록. `onStepChanged`, `onEscaped` 이벤트 |
| `StairWalkFeel` | 계단에 깔린 보이지 않는 경사면 + 한 칸마다 머리 살짝 내려가는 흔들림 (bobAmount, 0이면 끔) |
| `StepUnlocker` | 특정 단계부터 컴포넌트 켜기 (승강장 텔레포트 영역) |

## 씬 다시 만들기
`Tools > SubwayVR > 탈출 흐름 셋업` 을 실행하면 `Subway_Environment_Revision` 을 복사해서 `Escape_Basic` 을 새로 만들고 위 컴포넌트를 연결한다.
원본 씬·프리팹은 수정하지 않는다. Escape_Basic 에서 직접 고친 내용은 다시 만들 때 사라지므로, 수정은 셋업 코드(`Editor/SubwayVRSetup.cs`)에 반영하거나 씬을 복사해서 쓸 것.
- 열차 출입문 원본은 한 덩어리 메시라서 셋업 시 좌우 문짝으로 잘라 `VR/Generated/` 에 메시로 저장하고 원본 문은 비활성화한다.
- `Editor/ClaudeBridge.cs` 는 개발 자동화용 보조 도구라 지워도 게임에는 영향 없음.
