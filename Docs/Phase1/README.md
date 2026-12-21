# 저승 인양소 · Phase 1 타이틀

[게임 씬](../../Assets/Scenes/AfterRiver.unity) · [타이틀 코드](../../Assets/Scripts/Title) · [타이틀 화면](Title-1280x720.png) · [환경설정](Settings-1280x720.png)

## 공통 버튼 배치

두 가지 선택지가 있는 창에서는 왼쪽에 적용·확인·예, 오른쪽에 취소·아니요를 둔다. 종료도 왼쪽에 두되 기본 포커스는 취소다. 돌아가기만 있는 창에서는 가운데 정렬한다.

## 실행과 조작

Windows에서는 `Builds/Phase1/AfterRiver.exe`를 실행한다. 실행 파일과 같은 폴더의 데이터와 DLL을 함께 둔다. Unity에서는 AfterRiver 씬을 열고 재생한다. 기존 SampleScene은 테스트용으로 남겨두고 게임 빌드에는 AfterRiver만 등록했다. 기본 창은 1280×720이며 마우스로 크기를 조절할 수 있다.

- 첫 6초는 배가 들어오는 연출이다. Enter, Esc 또는 클릭으로 바로 메뉴를 연다. 이때 누른 키가 첫 항해로 전달되지 않는지 본다.
- 방향키 또는 마우스로 항목을 고르고 Enter 또는 클릭으로 연다. 이어하기는 항해 기록이 없어 잠겨 있다. Esc는 팝업에서 직전 선택으로 돌아가고 메뉴에서는 종료 여부를 묻는다.
- 기억 장부에서 잠긴 기록 세 개를 확인한다. 환경설정의 전체 음량·배경 음악·효과음은 클릭, 드래그 또는 좌우 방향키로 5%씩 조절한다. 위아래 방향키로 줄을 바꾼다. 움직임 줄이기도 지원한다. 적용하면 이번 실행에만 유지한다. 취소와 Esc는 미리 듣기 전 상태를 복원한다.
- 첫 항해는 사공의 첫 대사와 개발 중 안내까지만 제공한다. 저장 파일 관리에서 기록이 없음을 확인할 수 있다. 실제 저장과 재실행 후 설정 복원은 Phase 2, 서막과 연습은 이후 단계에서 연결한다.
- 종료창을 열면 오른쪽 취소가 먼저 선택된다. 왼쪽으로 이동해 종료를 확정하면 Windows에서는 앱이 닫히고 에디터에서는 재생이 멈춘다.

## 코드와 선택 이유

| 위치 | 적용과 이유 |
|---|---|
| [TitleController](../../Assets/Scripts/Title/TitleController.cs) | 입항, 메뉴, 팝업 중 입력을 받을 한 화면을 enum으로 구분한 상태 머신이다. 메뉴와 팝업의 CanvasGroup, SetActive, EventSystem.SetSelectedGameObject를 함께 제어해 뒤의 버튼과 포커스를 차단하고 복귀 위치를 되살린다. |
| [TitleButton](../../Assets/Scripts/Title/TitleButton.cs) | Observer 패턴으로 포커스, 확정, 취소를 알린다. 마우스와 키보드가 같은 버튼으로 들어오며 새 Input System의 UI 액션을 사용한다. Awake에서 비활성 버튼도 한 번에 모은다. OnEnable과 OnDisable에 같은 함수로 구독과 해제를 짝지어 재진입 시 중복을 막는다. |
| [TitleViewport](../../Assets/Scripts/Title/TitleViewport.cs) | 실제 창과 1280×720의 가로·세로 배율 중 작은 값을 고른다. 화면 크기가 바뀌어야 카메라와 UI를 조절한다. 남는 영역은 검은 띠로 가려 도트와 버튼의 비율을 유지한다. |
| [TitleShade](../../Assets/Scripts/Title/TitleShade.cs) | 메뉴 뒤만 어둡게 해 사공과 등불을 보존한다. OnPopulateMesh에서 정점 9개로 그라데이션을 만들며 새 그림이나 매 프레임 텍스처 생성이 필요 없다. |
| [HarborOpening](../../Assets/AfterRiver/TitleMotion/HarborOpening.cs) | PlayScheduled로 노 젓는 소리와 강의 환경음을 맞춘다. DSP 시계가 멈춘 경우 unscaledTimeAsDouble로 진행을 보완한다. SkipIntro는 환경음을 유지하며 입항 효과를 멈춘다. 78개 레이어를 다시 사용하고 프레임 번호가 같으면 표시 처리를 건너뛴다. |
| 오디오와 글꼴 | 새 환경음은 실제 소리와 부합하는 녹음을 우선한다. [패들 소리와 출처](../Phase0/README.md)는 Phase 0 승인본을 썼다. 버튼은 콘텐츠별로 분리한 WoodMove와 WoodPress를 작게 재생한다. 한글은 [Galmuri11](../../Assets/AfterRiver/Fonts/Galmuri-OFL.txt)을 uGUI Text에서 사용한다. |

## 음량과 버튼 사운드

| 항목 | 시작값 | 소리 |
|---|---:|---|
| 전체 음량 | 80% | Master에서 BGM과 SFX를 함께 조절한다. |
| 배경 음악 | 100% | BGM에서 RiverTheme의 저음과 RiverWind의 반복되는 바람·물결을 함께 조절한다. |
| 효과음 | 100% | SFX에서 Crossing의 입항·노·종소리와 메뉴 선택·확정 소리를 조절한다. |

[AfterRiver.mixer](../../Assets/AfterRiver/Audio/AfterRiver.mixer)의 Master 아래에 BGM과 SFX가 있다. 두 배경 트랙을 같은 그룹에 보낸다. 향후 음악과 지속되는 배경 연출은 BGM, 개별 동작과 UI는 SFX에 연결한다. 두 분류가 한 클립에 섞이면 제작 단계에서 나눈다. 각 AudioSource의 기본 음량은 1로 유지하고 설정값은 출력 그룹에 한 번만 반영한다.

TitleController는 Start에서 초기값을 적용한다. 슬라이더를 바꾸면 AudioMixer.SetFloat로 MasterVolume, BGMVolume, SFXVolume을 갱신한다. 선형 비율을 20 × log10(비율)로 바꿔 dB로 전달한다. 0%는 로그 계산을 건너뛰고 최저값 −80 dB에 소스 음소거도 적용한다. 재생 위치가 이어지므로 다시 올릴 때 입항부터 재시작하지 않는다.

[TitleVolumeSlider](../../Assets/Scripts/Title/TitleVolumeSlider.cs)는 Unity Slider의 0~20 정수 한 칸을 5%로 표시한다. 열 때는 SetValueWithoutNotify로 적용값을 복사해서 미리 듣기가 실행되지 않게 한다. 변경할 때만 onValueChanged가 음량과 숫자를 갱신한다. 취소와 Esc는 설정 세 개와 움직임을 함께 복원한다. 짧은 효과음은 드래그 중 겹치지 않도록 간격을 둔다.

[음원 생성 코드](../Phase0/Source/BuildHarborAudio.py)에서 Phase 0의 NightRiver를 음악과 환경음으로 나눴다. 두 루프는 같은 시각에 재생한다. 원래 음량에서 두 파일을 합치면 원본과 한 샘플당 최대 16비트 정수 1만큼 차이가 난다. 첫 검토 페이지의 합본은 유지했다.

버튼에는 Freesound의 [CC0](https://creativecommons.org/publicdomain/zero/1.0/) 음원을 사용했다. [BenjaminNelan의 Wooden Click](https://freesound.org/people/BenjaminNelan/sounds/321083/)은 이동할 때, [GameAudio의 Click - Wooden 2](https://freesound.org/people/GameAudio/sounds/220196/)는 확정할 때 재생한다. 공개 고음질 MP3를 44.1kHz 모노로 변환한 뒤 앞부분의 무음과 거친 고역을 줄이고, 재생 속도를 각각 원래의 84%, 78%로 낮췄다. [버튼 소리 미리듣기](Buttons.wav)는 이동 두 번, 확정 한 번 순이다.

## 재검사

[TitlePlayCheck](../../Assets/Tests/Title/TitlePlayCheck.cs)는 개발 빌드에서 `-checkTitle` 인자를 전달할 때만 동작한다. `-checkSkip`을 함께 쓰면 Enter로 건너뛴다. 가상 입력 장치를 사용해 실제 버튼을 조작한다. 검사 화면은 같은 크기의 RenderTexture로 저장하며 일반 배포 빌드에는 이 코드가 들어가지 않는다.


### 2026-12-21 검사 기록

- Windows 64비트 개발 빌드에서 [1024×768](Title-1024x768.png), [1280×720](Title-1280x720.png), [1920×1080](Title-1920x1080.png)으로 실행했다. 같은 빌드에서 UI 프레임, 입력 장치, 한글 글리프와 텍스트 너비를 검사했다. 4:3에서는 위아래에 검은 여백을 둔다. 일반 빌드의 시작 씬도 AfterRiver다.
- [입항](Arrival-1280x720.png)을 기다리거나 Enter로 넘기고 첫 선택을 확인했다. 방향키로 잠긴 이어하기를 건너뛰고 [기억 장부](Ledger-1280x720.png)에서 Esc를 눌러 원래 선택으로 복귀했다. 컨트롤러를 껐다 켜며 장부를 20회 열고 닫은 뒤에도 레이어는 78개였다. 프리팹 재활성화 시 입항은 재생되지 않았다.
- 전체·음악·효과를 75·95·50%로 조정하고, 각 그룹의 음량과 음소거, 최종 좌우 출력을 검사했다. Esc로 80·100·100% 복원을 확인했다. 85·50·50%로 적용한 뒤 다시 열어 확인했다. [출항 안내](Depart-1280x720.png), [저장 안내](Storage-1280x720.png), [종료 취소와 확정](Quit-1280x720.png)을 거쳐 정상 종료했다. 1024×768은 `-noaudio` 옵션으로도 건너뛰기와 자동 입항 완료를 확인했다.
- Unity 6000.7.1f1 에디터 Play 모드의 정박 중 120프레임을 기록했다. 최초 부분 프레임을 뺀 119프레임에서 HarborOpening, TitleController, TitleViewport 각각의 Update 마커 GC 할당 합계는 0 B였다. HarborOpening.Update의 프레임당 평균은 0.004 ms였다. 에디터 전체 프레임의 GC 중앙값은 8,251 B, Render 드로우 콜 중앙값은 134회다. 메뉴 전환 시점이나 실제 배포 빌드 전체의 비용을 뜻하지 않는다.
- 초기 검사에서 메뉴의 CanvasRenderer 누락을 수정했다. 창을 숨긴 개발 빌드의 화면 읽기 실패는 별도 렌더 타깃과 정렬 순서로 해결했다. 가상 마우스의 명시적 버튼 해제와 검사 전용 포커스 설정을 적용한 뒤 다시 검증했다. 사용자 PC에서의 실제 조작감과 청감은 사용자 검증으로 남긴다.

## 사용자 확인 순서

1. 기본 창에서 타이틀이 나온 뒤 첫 버튼이 명확한지, 이어하기가 잠긴 이유가 보이는지 살펴본다.
2. 기억 장부 → Esc → 환경설정 → 음량 변경 → 취소 → 종료 → 취소를 실행한다. 직전 선택과 음량이 복원되는지 본다.
3. 창을 4:3과 16:9로 바꿔 한글과 화면 가장자리를 확인한다. 종료 후 재실행해서 입항을 넘겨도 첫 항해가 자동 선택 실행되지 않아야 한다.

최종 일반 빌드는 오류 0건, 경고 0건이었다. TitlePlayCheck가 일반 빌드의 어셈블리에 없는 것을 확인했다. 10초 시작 검사에서 게임 예외가 없었다. 이 PC에서 D3D12 진단 큐 조회 실패 메시지(0x80004002)가 기록됐으나 그래픽 장치 초기화와 조작 검사는 정상 완료됐다.


### 배경 음악 0% 재현 검사

Windows 검사 빌드에서 전체 55%, 음악 0%, 효과음 100%를 재현했다. 입항이 끝나고 다른 효과가 없는 상태에서 AudioListener.GetOutputData로 양쪽 채널을 각각 4,096개씩 6회 읽었다. 1280×720에서 배경 활성 시 최대 절댓값 0.07699, 배경 음악을 0%로 변경한 뒤 0, 단발 효과 재생 시 0.04321이었다. 효과음까지 끄면 0, 음악만 켜면 0.07354, 전체 0%에서는 0이었다. 1920×1080에서 입항을 건너뛴 뒤에도 같은 조건으로 통과했다. 입력 슬라이더의 눈금이나 출력 그룹 값만으로 청감 결과를 판단하지 않는다.
