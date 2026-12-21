# 저승 인양소 · 첫 출근과 강림의 명령

기획 v8 · Unity 6000.7.1f1 · Windows x64 · 2026-12-22 · 새 출근과 튜토리얼 재시작 사용자 검증 완료

## 직접 확인하기

1. [첫 출근 체험](../../Builds/Phase4/PreviewTutorial.cmd)을 실행한다. 개발 빌드에서 매번 별도 프로필을 만들므로 실제 진행을 유지한 채 시험할 수 있다. 첫 인양 성공 후 타이틀에서 [새 출근 시작](../../Builds/Phase4/Checks/RestartChoice-1280x720.png)을 누르면 시작 방법을 고른다. [일반 실행](../../Builds/Phase4/AfterRiver.exe)은 기존 프로필을 쓴다. 새 출근을 확정하면 현재 판이 교체된다.
2. [강림의 명령](../../Builds/Phase4/Checks/Orders-1280x720.png)은 한 글자씩 나온다. 도중에 대화창을 누르면 남은 문장이 완성되고 다음 클릭은 다음 대사로 넘어간다. Space와 설정에서 활성화한 Enter도 같은 순서다. 대화 건너뛰기는 바로 강가로 이동한다.
3. [첫날](../../Builds/Phase4/Checks/River-1280x720.png)은 초승달만 나온다. 첫 줄 왼쪽부터 토끼 → 선비 → 토끼 → 선비는 13닢이다. 두 번째 토끼는 첫 순서가 아니므로 수당이 없다. [고리](../../Builds/Phase4/Checks/NextSoul-1280x720.png)는 다음에 이을 영혼을 가리킨다. 다른 칸에서 시작하거나 경로를 잘못 잇거나 일찍 놓으면 기회가 차감되지 않는다. Esc 또는 설정에서 켠 우클릭으로 취소한다.
4. [흡입](../../Builds/Phase4/Checks/Suction-1280x720.png)을 지켜보거나 Space로 넘긴다. 첫 줄 오른쪽 넷도 13닢, 둘째 줄 왼쪽 넷은 10닢이어서 합계 36닢이다. [할당 달성](../../Builds/Phase4/Checks/Receipt-1280x720.png) 뒤에도 남은 두 번을 쓸 수 있다.
5. 다섯 번이 끝난 시점에 36닢이 없으면 [참수](../../Builds/Phase4/Checks/Failure-1280x720.png)다. 타이틀에 결과를 남기고 이어하기를 잠근다. [재출근](../../Builds/Phase4/Checks/FreeRun-1280x720.png)은 첫날부터 시작한다. 바로 시작을 선택하면 명령 대화와 경로 제한이 사라진다. 첫 줄 왼쪽 네 명을 거꾸로 이으면 12닢이다.

## 새 출근 선택

- **바로 시작**을 누르면 현재 근무를 교체하고 첫날 강가에서 자유롭게 시작한다.
- **튜토리얼부터**를 누르면 첫날로 돌아가 강림의 명령부터 다시 진행한다. 첫 인양을 완료하기 전에 나가면 이어하기로 안내를 다시 볼 수 있다. 참수 뒤에도 같은 선택창이 열린다.
- **취소** 또는 Esc로 돌아가면 기존 기록을 그대로 이어갈 수 있다. 의도치 않은 초기화를 막기 위해 오른쪽 취소 버튼을 먼저 선택한다.
- [TitleController](../../Assets/Scripts/Title/TitleController.cs)는 Awake에서 기존 버튼을 Instantiate로 한 번만 복제한다. 같은 외형과 키보드 조작을 공유하며 SetActive로 새 출근 창에만 표시한다. [SaveService](../../Assets/Scripts/Save/SaveService.cs)의 RestartTutorial은 새 강가와 완료 표시를 한 번에 기록하고 설정과 연습 진행을 보존한다.

## 연출 구현

- [ShiftStory](../../Assets/Scripts/Shift/ShiftStory.cs)는 입항 중 Resources.LoadAsync로 준비한다. 같은 씬에서 가림막 아래 화면을 교체한다. 배 이동은 2.55초, 강가 전환은 0.95초다. 시간으로 대사가 넘어가지는 않는다.
- 주인공은 HarborOpening의 pose0~7을 Image.sprite로 공유하고 대답하지 않는다. [강림의 시트](../../Assets/AfterRiver/Resources/FirstShift/Magistrate.png)는 40×44px 8프레임이다. 글자가 나올 때만 눈빛과 구슬 프레임이 바뀐다. 일반 글자는 52ms, 문장 부호는 240ms를 둔다. 마찰음 세 개는 SFX로 보내고 완성 클릭 시 전용 AudioSource를 정지한다.
- [BuildMusic](BuildMusic.py)의 낮은 현, 불협 음정의 종과 북을 합성했다. [타이틀](../../Assets/AfterRiver/TitleMotion/HarborSong.wav) 60초, [강가](../../Assets/AfterRiver/TitleMotion/CrossingSong.wav) 48초를 1.35초간 교차 재생한다. 바람과 물소리는 SFX, 음악은 BGM이다. 기존 물소리는 [Paddle](../Phase0/Source/Paddle)의 316589·316598, 도장은 WoodPress를 사용한다.
- [ShiftSuction](../../Assets/Scripts/Shift/ShiftSuction.cs)은 4개의 영혼 이미지, 잔상 32개와 파문 3개를 재사용한다. 직접 담은 순서대로 0.115초 간격, 0.84초씩 움직이고 약 1.19초에 네 명이 들어간다. 그 뒤 물품 발동을 시작한다. 움직임 줄이기에서는 흡입 대신 수치를 남긴다.
- [영혼 데이터](../../Assets/AfterRiver/Resources/FirstShift/Ferry.json)의 firstDay와 weight로 등장과 보충을 제한한다. 이전 판은 미해금 영혼만 교체하고 첫 인양 전에는 고정 안내 배열을 복원한다. 수익과 인원, 남은 횟수는 유지한다. 적용한 배치는 다음 인양을 확정할 때 저장한다.

## 물품과 직급

수습은 4칸으로 시작한다. 정식과 선임 승진마다 1칸씩 열리고 수석에서도 6칸을 유지한다. 승진 때 물품을 자동으로 받지 않는다. 새 판은 수습으로 돌아간다. 첫 인양을 안내할 때만 하단에 수당 설명을 놓고 이후 장착 칸을 표시한다. 호리병에 직접 담는 인원과 장비 강화는 별도 규칙이다.

| 검수용 물품 | 직급 | 추가 발동 | 누적 배율 | 첫 줄 지급 |
|---|---|---|---:|---:|
| 0개 | 수습 | 기본과 수당 | ×1.00 | 19닢 |
| 1개 | 수습 | 달빗 | ×1.12 | 21닢 |
| 4개 | 수습 | 붉은 댕기, 먹빛 벼루, 솔잎 | ×1.49 | 28닢 |
| 5개 | 정식 | 은방울 | ×1.63 | 30닢 |
| 6개 | 선임 | 금관 | ×1.73 | 32닢 |

같은 병에서 발동한 보너스율은 더한 뒤 원금에 적용하고 마지막에만 버린다. 여섯 개일 때 19 × 1.73 = 32.87이므로 32닢이다. 비교 모드는 개발 빌드와 에디터에서만 제공한다. 물품, 난수, 품삯과 횟수는 본편에 쓰지 않는다.

본편은 첫날 강림의 명령, 인양 다섯 번, 할당 미달 시 참수와 타이틀의 근무 장부까지다. Phase 5에서 보고와 납부, Phase 6에서 구매와 교체, Phase 7에서 2·4일차 정산 뒤 실제 승진과 칸 해금을 연결한다. 지금은 선임을 검수할 때만 6칸을 채운다.

## 구현 선택

| 코드 | 선택한 이유 |
|---|---|
| [ShiftProgress](../../Assets/Scripts/Save/ShiftProgress.cs) | 승진 횟수로 칸 수를 계산한다. 다시 불러올 때 해금 수가 더해질 여지를 줄인다. 현재 본편에는 첫날 상태만 허용한다. |
| [HaulRules](../../Assets/Scripts/Harvest/HaulRules.cs) | 한 번의 드래그를 하나의 명령으로 처리한다. 이전 좌표와 지금 좌표 사이를 선분으로 검사해 진행 순서대로 최대 네 자리를 고른다. 재사용 배열로 정렬하며 같은 자리를 두 번 세지 않는다. 미리보기는 난수를 소모하지 않는다. |
| [ShiftController](../../Assets/Scripts/Shift/ShiftController.cs) | 입력, 명령서, 인계, 팝업을 상태로 구분한다. 저장 성공 뒤 Committed 이벤트를 발행하는 Observer 방식을 써서 표시를 건너뛰어도 다시 지급되지 않는다. OnEnable과 OnDisable에서 구독과 해제를 짝지어 처리한다. |
| Update, Time.unscaledDeltaTime, Time.frameCount | 버튼과 드래그를 프레임마다 읽는다. 전환이 게임 배속에 묶이지 않고, 닫은 클릭이 다음 화면의 첫 입력이 되지 않는다. OnApplicationFocus에서 미확정 입력을 취소한다. |
| RectTransformUtility.ScreenPointToLocalPointInRectangle | 화면 비율과 캔버스의 카메라 설정에 맞춰 포인터를 1280×720 기준 강가 좌표로 바꾼다. |
| [ShiftView](../../Assets/Scripts/Shift/ShiftView.cs) | 24px 셀 12열 × 3행을 RawImage.uvRect로 잘라 쓴다. 좌상단에서 세는 JSON의 행을 뒤집는다. 40자리와 물결, 물품 칸은 다시 사용한다. 색 외에 초승달·마름모·별과 발동 마크가 있다. |
| [ShiftEffects](../../Assets/Scripts/Shift/ShiftEffects.cs) | AudioSettings.dspTime과 AudioSource.PlayScheduled로 현악기 음과 슬롯 강조의 기준 시각을 맞춘다. 시간 간격은 140·120·100·90·80ms다. 짧은 물방울에는 PlayOneShot을 쓴다. 기존 효과음 믹서를 공유하고 오디오 시계가 멈추면 화면 시간으로 인계를 마친다. |
| [SaveService](../../Assets/Scripts/Save/SaveService.cs) | JsonUtility로 스키마 5의 프로필에 firstHaulComplete를 함께 저장한다. 새 출근으로 인양 횟수가 초기화되어도 이 표시는 유지한다. 스키마 4는 기존 인양 횟수가 1 이상이면 완료로 간주한다. 이전 연습 데이터는 별도 필드에 보존한다. 새 게임 규칙과 이전 연습 기록은 섞지 않는다. |

## 첫 인양의 판정과 표시

- 입력할 때 [HaulRules](../../Assets/Scripts/Harvest/HaulRules.cs)가 이미 수집한 최대 네 칸을 순서대로 검사한다. 인양 확정 직전에도 같은 조건을 확인한다. 같은 자리를 다시 스쳐도 중복으로 담지 않는다.
- [ShiftView](../../Assets/Scripts/Shift/ShiftView.cs)에서 반투명 사각형 네 장과 고리를 한 번 생성한다. GameObject.SetActive로 안내 묶음을 함께 숨기고 RectTransform.anchoredPosition으로 다음 자리만 옮긴다. 별도의 마스크 재질이나 매 입력마다 새 이미지가 필요하지 않다.
- 완료 여부와 품삯을 한 번에 저장하므로 저장 실패, 대화 건너뛰기, 연쇄 비교만으로 안내가 사라지지 않는다. 첫 인양 전에 게임을 종료하면 다음 접속에도 안내한다.

## 검증 기록

- [편집 모드](../../Assets/Tests/Harvest/Editor/HaulRulesTests.cs) 전체 44건 통과. 초기화 쓰기 실패 시 이전 진행 유지, 성공 후 재로드 시 설정과 연습 기록 보존도 검사했다. 경로 제한, 저장 실패와 재시도, 이전 버전의 첫 인양 전후 기록을 확인했다. 날짜별 50개 시드에서 최초 배치와 5회 보충을 확인했다. 등장 가능 종류·수당·기존 판 변환·참수 경계·승진 상한·저장 복원도 검사했다.
- [Windows 입력 검증](../../Assets/Tests/Title/ShiftPlayCheck.cs)은 독립 프로필을 사용한다. 이번 변경에서는 새 출근 취소 후 12닢 이어하기, 튜토리얼 재시작과 재완료, 바로 시작, 참수 후 선택창을 검증했다. 이전 검증에서는 기본 화면, 앱 재실행, 1024×768 고대비·적녹 보정·움직임 줄이기·무음, 36닢 달성과 채널 분리, 미달 종료 모두 실패 0건이다. 잘못된 경로와 중도 해제 후 재시도, 비교 모드 복귀, 재실행 및 참수 뒤 자유 인양까지 확인했다. 5가지 연쇄 지급액도 일치했다. 포커스 상실은 콜백을 호출해 모의 검증했다.
- 입력 직전과 연출 종료를 구분했다. 금액 확정은 놓는 프레임에 한 번만 일어난다. AudioListener.GetOutputData로 바람만, 타이틀 음악만, 강가 음악만 켰을 때 각각 출력이 있고 전체 음소거 시 피크가 0인지 확인했다. 음색 선호와 실제 출력 기기의 지연은 수동 확인 대상이다.
- 이번 Windows 개발 빌드 보고서는 오류 0건, 경고 0건이다. 편집기에서 기존 UiPalette.cs의 정적 멤버 정리 관련 UAL0010·UAL0013 경고가 남아 있다. 실기기 성능과 7일 밸런스는 후속 검증이다.
