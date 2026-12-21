# Phase 3 · 서막과 고정 연습판

[서막](Prologue-1280x720.png) · [엽전 묶음](Pair-1280x720.png) · [금비녀](Hairpin-1280x720.png) · [3층](Bells-1280x720.png) · [연습 정산](MistResult-1280x720.png) · [첫째 밤](FirstNight-1280x720.png)

## 직접 확인하기

프로젝트 폴더의 `Builds/Phase3/AfterRiver.exe` 또는 Unity의 [AfterRiver 씬](../../Assets/Scenes/AfterRiver.unity)에서 **첫 항해 시작**을 고른다. 첫째 밤의 목표와 시도 횟수 안내까지 진행할 수 있다. 실제 첫째 밤 인양은 Phase 4에 연결한다.

1. **서막**에서 다음 또는 Enter로 세 대사를 읽는다. 두 번째 대사에서 Esc로 돌아간 뒤 이어하기로 같은 대사가 나오는지 확인한다. 대화 건너뛰기 또는 Space는 첫 연습으로 연결된다.
2. **1층**에서 왼쪽 두 칸 중 하나를 클릭하거나 1, 2 중 하나를 누른다. 두 엽전에 선택 테두리가 생긴다. 내려가기 또는 Enter로 함께 건지면 무게 2와 24냥이 표시된다.
3. **2층**에서 가운데 금비녀를 선택하고 내려간다. 무게 5와 회수액 81냥을 확인한다. F1을 누르면 현재 목표와 켜져 있는 조작법이 표시된다.
4. **3층**에서는 아래 세 방법 중 하나를 고른다. 결과 화면에서 다시 연습하기로 다른 경로를 확인할 수 있다. 안개 속 물건은 연습에 한해 고정이다.
5. **첫째 밤으로**를 누르면 연습 짐을 강으로 돌려보내고 뱃삯 0/290냥, 인양 1/4회로 시작한다. 다시 연습하기 또는 타이틀로를 선택한다. 이어하기가 있으면 새 항해는 덮어쓰기 확인을 거친다. 오른쪽 취소가 기본 선택이다.

| 3층에서 선택한 행동 | 기본값 | 무게 | 최종 금액 |
|---|---:|---:|---:|
| 회수하기 또는 우클릭 | 54 | 5 | [81냥](Recovered-1280x720.png) |
| 오른쪽 공개 방울을 고른 뒤 내려가기 | 54 + 18 | 7 | [108냥](OpenResult-1280x720.png) |
| 가운데 안개 방울을 고른 뒤 내려가기 | 54 + 36 | 7 | [135냥](MistResult-1280x720.png) |

[마우스 경로](OpenBell-1024x768.png)는 조작 탭 단축키 세 개를 끈 뒤 각 칸과 아래쪽 행동 버튼을 클릭한다. [도움말](Help-1280x720.png)은 화면 상단에서 열 수 있다. 선택 불가 칸을 누르면 이유를 표시하고 현재 선택을 유지한다.

## 구현과 저장

- [PracticeRules](../../Assets/Scripts/Practice/PracticeRules.cs)는 고정 테이블을 읽은 뒤 단계별로 허용된 명령을 판정한다. 클릭과 단축키가 동일한 `VoyageCommand`를 전달한다. 명령마다 클래스를 만들지 않고 한 곳에서 유효성을 확인한다. 배율은 반 단위 정수로 보관하고 마지막에 한 번 나눈다. 미리보기는 진행 값의 복사본만 사용한다.
- [VoyageController](../../Assets/Scripts/Voyage/VoyageController.cs)는 활성 화면의 InputActionMap을 OnEnable에서 켜고 OnDisable에서 끈다. InputAction.performed로 키 입력을 한 번 받고 항해 중 UI Submit 중복을 막는다. 같은 프레임의 두 번째 명령과 인양 연출 중의 재입력을 차단한다.
- [VoyageView](../../Assets/Scripts/Voyage/VoyageView.cs)는 단계 또는 선택 변경 때 기존 칸과 무게 눈금을 갱신한다. Update에서는 자석·줄과 연출 시간만 처리한다. Time.unscaledDeltaTime을 사용해 UI 동작을 게임 시간과 분리했다. PlayOneShot으로 효과음을 같은 SFX 그룹에 전달한다. [PracticeWater](../../Assets/Scripts/Voyage/PracticeWater.cs)는 10fps로 수면 광점과 부유물을 한 메시에서 갱신한다. 움직임 줄이기에서는 연출을 생략한다.
- [SaveService](../../Assets/Scripts/Save/SaveService.cs)는 새 항해 시작과 유효한 단계 이동·칸 선택·인양·회수마다 변경된 진행을 검증하고 저장한다. 인양 확정 후 연출 중 종료해도 저장된 한 수만 반영한다. 형식 v3에 선택 칸, 무게, 기본값, 배율 가산치를 추가했다. 기존 v1·v2를 읽고 다음 기록부터 v3로 교체한다. 타이틀과 Windows 빌드는 같은 사용자 폴더를 사용한다. 예전 빌드는 v3 파일을 읽을 수 없다.

## 검증 기록

- Unity Edit Mode에서 [저장 검사](../../Assets/Tests/Save/Editor/SaveServiceTests.cs) 20건, [연습 규칙](../../Assets/Tests/Practice/Editor/PracticeTests.cs) 5건이 통과했다.
- [실행 검사](../../Assets/Tests/Title/VoyagePlayCheck.cs)는 개발 빌드에서만 `-checkTitle -testProfile <GUID> -checkVoyage start`로 시작한다. 같은 GUID로 `middle`, `finish` 순서로 각각 새로 실행한다. 두 번째 대사에서 종료하고 다시 읽은 뒤 3층에서 오른쪽 칸 선택 후 종료했다. 재실행 시 무게 5, 현재 81냥, 예상 108냥이 복원됐다. [새 판 취소](Overwrite-1280x720.png), 새 판 확정, 대화 건너뛰기, 연속 Enter, 도움말 입력 차단, 세 정산 결과와 첫째 밤 복원도 확인했다.
- 시험 사본은 로컬 `Builds/Phase3QA/Fixtures/start/slot.json`과 `Builds/Phase3QA/Fixtures/middle/slot.json`에 있다. 각각 대사 2와 3층에서 저장했다. 처음부터는 새 GUID를 쓴다. 중간 재검사는 새 시험 GUID의 `Builds/Phase3QA/Checks/Profiles/<GUID>/slot.json`에 해당 사본을 복사해 다음 단계를 실행한다. 실제 사용자 슬롯을 덮어쓰지 않는다.
- 1280×720에서 재실행 및 타이틀·음량·환경설정 회귀 검사를 통과했다. 1024×768에서 단축키 끔, 녹색약 보정, 고대비 및 움직임 줄이기를 함께 켜서 검사했다. 1920×1080에서도 세 경로를 통과했다. 두 추가 해상도는 오디오 비활성 상태였다.
- 일반 Windows x64 빌드의 오류·경고는 0건이었다. 개발 빌드에서는 이전과 같이 셰이더 경고 210건이 남았다. 사용자 확인은 대기 중이다.
