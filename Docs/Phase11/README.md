# 저승 인양소 · Phase 11 청등

사용자가 고른 D 시안의 기본 밝기를 적용했다. 밝기 조절은 시안에서만 제공한다. 검증용 Windows 빌드가 있다면 [화면 20장](../../Builds/Phase11/index.html)을 열어 각 장면을 원본 크기로 확인할 수 있다.

## 바로 확인하기

[Phase 11 빌드 폴더](../../Builds/Phase11)에서 원하는 바로가기를 실행한다. 각 파일은 개발 빌드의 별도 프로필을 사용한다. 같은 바로가기를 다시 실행하면 해당 프로필의 진행이 남는다. 빌드와 검사 기록은 로컬 전용이다.

| 실행 파일 | 확인할 곳 |
|---|---|
| Fresh.cmd | 새 출근 → 강림차사의 첫 명령 → 인양. 대사 도중 클릭하면 한 줄이 완성된다. |
| ThreeSlots.cmd | 출근 기록에서 세 칸의 날짜와 선택 표시를 확인한다. |
| Cork.cmd | 이어하기 후 도깨비 마개의 세 결과와 선택 반복 체크를 비교한다. |
| Forge.cmd, EchoShop.cmd, Exchange.cmd | 이어하기 후 대장간, 장터의 뒷장, 물품 교체 전후를 확인한다. |
| Promotion.cmd, Verdict.cmd, Final.cmd | 이어하기 후 보고와 확인을 진행해 승진, 참수, 마지막 명령을 확인한다. |
| Contrast.cmd, Reduced.cmd | 고대비와 움직임 줄이기를 각각 비교한다. |

새 Windows 개발 빌드를 Builds/Phase11/AfterRiver.exe로 만든 경우 프로젝트 루트에서 `python Docs/Phase11/MakeSamples.py`를 실행하면 이 바로가기들이 새 프로필을 가리키게 된다. 기존 검증 프로필은 지우지 않는다.

## 공통 UI 설계

- [BlueLanternSkin](../../Assets/Scripts/UI/BlueLanternSkin.cs)은 플라이웨이트 패턴을 적용한다. 창과 버튼이 같은 도트 조각을 공유하고 선택 상태와 위치는 각 UI가 관리한다. [TitleSkin](../../Assets/Scripts/Title/TitleSkin.cs)에서 기본·고대비 스킨을 필요할 때 한 번씩 만든다. 인양 판정과 세이브 데이터는 그대로 유지한다.
- 목재 상단과 황동 장식, 초승달, 좌우 청록 등불은 큰 창에서 사용한다. 좁은 버튼과 보유품 칸에는 테두리와 음영을 사용해 숫자와 이름의 자리를 확보한다. 대화는 이름표와 본문을 분리하고 다음 버튼을 유지한다. 마개 창은 호리병, 동전, 빠져나가는 영혼으로 결과를 구별한다.
- `Texture2D.SetPixels32`로 192×128 아틀라스에 24개 도트를 한 번에 기록한다. `Apply(false, true)`로 밉맵 생성을 생략하고 CPU 쪽 픽셀 복사본을 해제한다. `FilterMode.Point`로 픽셀 경계를 보존한다. 소유자 종료 시 `Destroy`로 스프라이트와 텍스처를 정리한다.
- `Sprite.Create`에 테두리 폭을 주고 `Image.Type.Sliced`로 그려 대화창이 넓어져도 모서리의 도트 크기를 유지한다. `Selectable.Transition.SpriteSwap`으로 가리킴·키보드 선택·누름·비활성 상태를 표시해 버튼의 클릭 영역이 바뀌지 않는다.
- 장식은 `raycastTarget = false`로 두고 대화 본체가 입력을 받는다. [LanternLight](../../Assets/Scripts/UI/LanternLight.cs)는 `Time.unscaledTime`을 사용해 일시정지 중에도 같은 속도로 두 프레임을 전환한다. 0.55초 단위로 상태가 달라질 때만 그림을 바꾼다. 움직임 줄이기를 켜면 밝은 프레임에 고정한다.

## 검증 기록 · 2026-12-22

Unity 6000.7.1f1 편집 모드 103건 통과. Windows x64 개발 빌드 경고 0건, 오류 0건. [청등 검사](../../Assets/Tests/Title/LanternPlayCheck.cs)에서 아틀라스 공유, 가리킴, 누름 전후 크기, 대사 완성, 도감·도움말·일시정지 복귀와 장식의 입력 차단 여부를 확인했다. 첫 타이틀 검사에서 대화곡과 장터곡을 효과음으로 판정하던 테스트를 실제 믹서 그룹에 맞췄다. 음악 재생 코드는 유지했다.

| 크기 | 실행한 검사 |
|---|---|
| 1280×720 | titleUI, weekLantern, shopGuide, weekForge, weekShop, weekSwap, weekKeep, weekPromotion, weekLose |
| 1920×1080 | titleHD, weekSaveMenu, weekEnding, weekPerf11 |

## 성능

Ryzen 9 7950X, RTX 4070 Ti SUPER, 1920×1080 창 모드, 120fps 제한, 수직 동기화 끔. 난수 상태 4, 영혼 36명 인계와 물품 6개 효과가 겹치는 조건이다. [이전 측정 도구](../Phase10/Summarize.py)의 표본 검사와 P95 산식을 적용했다. Phase 10의 4회차와 Phase 11의 1회 측정을 비교했다.

| 구간 | 이전 P95 ms | 청등 P95 ms | 청등 최대 ms | 청등 GC 할당 P95 B |
|---|---:|---:|---:|---:|
| 대기 60초 | 8.349 | 8.350 | 8.796 | 0 |
| 인양 100회 | 8.351 | 8.346 | 8.645 | 1,512 |
| 일시정지 열고 닫기 20회 | 8.334 | 8.402 | 8.481 | 208 |
| 수동 저장 30회 | 8.747 | 8.549 | 13.192 | 94,008 |

대기 7,196프레임 모두 GC 할당 0 B. 전체 구간에서 16.7ms 초과 프레임은 0건이다. 연쇄 표시 18개를 확인했고 예약음과 표시 관측 시각의 최대 차이는 13.67ms였다. 대기 중 Canvas.PrepareBatches P95는 0.0305ms에서 0.0360ms로 측정됐다. 이는 캔버스 배치 준비 시간이며 UI 드로우 콜 수는 별도로 측정하지 않았다. 다른 기기와 실제 배포 빌드는 Phase 12 검증 대상이다.
