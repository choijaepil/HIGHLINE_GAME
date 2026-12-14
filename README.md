# HIGHLINE — 외줄 위의 거리

PC 키보드용 3D 엔드리스 균형 아케이드 프로토타입입니다. 곡예사, 균형봉, 외줄, 가상 도시, 새를 런타임에 구성합니다. 도시 외벽에 Poly Haven의 콘크리트 텍스처를 사용합니다.

![도시, 협곡, 우주 코스 미리보기](Previews/HIGHLINE-courses.jpg)

## 실행

[Windows 데모 다운로드](https://github.com/choijaepil/HIGHLINE_GAME/releases)에서 ZIP을 받아 압축을 푼 뒤 HIGHLINE.exe를 실행합니다. Unity 프로젝트는 6000.6.8f1에서 Assets/Scenes/Highline.unity를 열어 실행합니다.

## 코스

시작 화면의 좌우 버튼이나 방향키로 코스를 선택합니다. 선택한 코스의 의상을 입고 출발하며 최고 거리는 코스마다 따로 저장됩니다.

- 도시 · 마지막 전철 — 야간 고가철도와 크레인 사이를 건넙니다. 덮개가 열리면 짧은 배기를 보정하고, 매달린 자재는 숙여서, 줄의 진동은 점프로 피합니다.
- 자연 · 운해 협곡 — 협곡 위 산길에서 가문비나무의 움직임을 보고, 계곡 안개 너머 강을 내려다봅니다.
- 우주 · 지구의 가장자리 — 회전식 저궤도 정거장에서 도킹 파동을 넘고, 자세 제어 분사로 생긴 회전을 반대 입력으로 멈추며, 탐색등 높이에 맞춰 드론을 피합니다.

## 조작

- `← / →`: 왼쪽으로 기울면 `→`, 오른쪽으로 기울면 `←`를 누르고 중심 직전에 뗍니다.
- `Space`: 점프
- `Ctrl`: 숙이기
- `Esc`: 일시정지

## 규칙

- 곡예사는 자동으로 전진하며, 거리가 늘수록 최고 속도까지 서서히 빨라집니다.
- 바람, 비, 새가 없는 구간에서도 몸이 흔들립니다. 방향키를 누르는 동안 보정이 세지고, 중심을 지나 계속 누르면 반대쪽으로 기울어집니다.
- 생존 거리를 미터로 기록하고, 최고 기록은 로컬에 저장합니다.
- 100m 구간 안에서 난이도가 서서히 올라가며 새 위험이 차례로 추가됩니다.
- 아침·낮·저녁·밤·새벽은 500m마다 순환합니다.
- 도시는 1,000m마다 중앙 업무 지구 → 고층 공사 구역 → 주거 타워 지구 → 강변 고층 지구 순으로 바뀌고, 4,000m부터 다시 순환합니다.
- 협곡의 비는 90m 동안 이어지고, 강풍·비·새는 화면 알림과 배경 단서로 예고됩니다.
- 추락 후 결과 화면에서 재도전할 수 있습니다.

## 라이선스

- UI 글꼴은 Barlow Condensed와 Pretendard를 사용합니다. 각 글꼴의 SIL Open Font License 1.1 원문과 저작권 표시는 `Assets/Resources/HighlineUI`에 포함합니다.

HIGHLINE 원본 코드와 직접 생성한 화면 요소는 `LICENSE`의 MIT 조건으로 공개합니다. Unity 엔진과 프로젝트 패키지는 각 제작자의 이용 약관과 라이선스를 따릅니다.

- [Concrete Wall 004](https://polyhaven.com/a/concrete_wall_004) · Poly Haven. 사진 Charlotte Baglioni, 가공 Dario Barresi. `Assets/Resources/HighlineArt/concrete_wall_004_diff_1k.jpg`에 1K 색상 텍스처를 포함합니다. [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)은 이 텍스처에 적용됩니다.

- HIGHLINE was made with Unity®. Unity is a trademark or registered trademark of Unity Technologies.
- Copyright © 2005–2026 Unity Technologies. All rights reserved.
