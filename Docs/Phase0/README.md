# 저승 인양소 · Phase 0 리소스

[검토 페이지](index.html) · [Unity 원본 폴더](../../Assets/AfterRiver) · [그림 목록](../../Assets/AfterRiver/Data/Sprites.json) · [음원 목록](../../Assets/AfterRiver/Data/AudioCues.json)

파일 탐색기에서 `index.html`을 연다. 이미지와 소리는 프로젝트 파일을 직접 사용한다. JSON 예시는 생성 시점의 사본이다. 수치 수정 시 `Data` 원본과 검토 페이지의 표를 함께 갱신한다. 문서만 다른 위치에 옮기면 상대 경로가 끊어진다.

## 달빛 나루터 · 타이틀 연출

[소리가 있는 27초 영상](Harbor.mp4) · [무음 동작 보기](TitleIdle.gif) · [Unity 프리팹](../../Assets/AfterRiver/TitleMotion/HarborOpening.prefab) · [아틀라스](../../Assets/AfterRiver/TitleMotion/Harbor.png)

검토 페이지는 무음으로 시작한다. **소리와 함께 처음부터**를 누르면 두 음원을 함께 재생한다. **입항 건너뛰기**는 사공이 정박한 장면으로 이동하고 입항 소리를 끈다. 운영체제에서 동작 줄이기를 켜면 정박한 화면에서 멈춰 시작한다.

| 시간 | 장면 | 소리 |
|---|---|---|
| 0~0.5초 | 달빛 아래 빈 나루터에 푸른 혼불이 먼저 나타난다. | 낮은 종이 왼쪽 멀리서 울리고 바람이 이어진다. |
| 0.5~4.6초 | 배가 왼쪽에서 들어와 속도를 줄인다. 노가 잠겼던 자리에 물결이 퍼진다. | 노 젓는 소리가 왼쪽에서 중앙으로 이동한다. |
| 4.6~6초 | 배가 살짝 밀렸다 돌아오고 사공이 노를 내려놓는다. 제목이 떠오른다. | 마지막 물살이 잦아들면서 높은 종의 잔향이 남는다. |
| 6~26초 | 정박 구간이다. 구름과 새 떼, 안개, 흔들리는 배와 등불 반사, 깃발, 양쪽 갈대가 서로 다른 주기로 움직인다. | 물소리와 바람, 약간씩 음높이가 다른 낮은 지속음이 남는다. 입항 효과는 반복하지 않는다. |

### 노 젓는 소리의 출처와 편집

EpicWizard가 캐나다 오카나간에서 녹음한 [Water - Paddle Strokes](https://freesound.org/people/EpicWizard/packs/17730/)의 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 음원을 사용했다. Freesound의 공개 고음질 MP3 미리듣기를 44.1kHz 모노 PCM으로 변환해 [제작 원본 폴더](Source/Paddle)에 보관했다. 아래 시간은 재생 시작점이다.

| 시점 | 녹음 | 연출 |
|---|---|---|
| 0.08초 | [Water_Paddle_soft_023](https://freesound.org/people/EpicWizard/sounds/316598/) | 화면 왼쪽 밖에서 작게 들린다. |
| 1.29초 | [Water_Paddle_med_005](https://freesound.org/people/EpicWizard/sounds/316588/) | 뱃머리가 들어오며 물살이 길게 이어진다. |
| 2.53초 | [Water_Paddle_med_014](https://freesound.org/people/EpicWizard/sounds/316595/) | 배가 가까워질 때 물살이 가장 선명하다. |
| 3.91초 | [Water_Paddle_med_004](https://freesound.org/people/EpicWizard/sounds/316589/) | 마지막으로 짧게 저은 뒤 잔물방울이 사라진다. |

기존의 매번 반복되던 저역 잡음, 185Hz 진동음과 정박 시 두 번의 타격음을 뺐다. 녹음마다 기포가 튀는 중역과 저역 울림을 조절했다. 원래 물방울의 시간차는 유지했다. 결과물 [Crossing.wav](../../Assets/AfterRiver/TitleMotion/Crossing.wav)에 도입부의 종과 제목 효과가 함께 들어간다.

### Unity 연결과 비용

- 전용 폴더 [TitleMotion](../../Assets/AfterRiver/TitleMotion)에서 관리한다. 기존 정지 배경과 대기 시트의 도트를 활용하고 노·뱃전·새·혼불·갈대·안개·반사광을 별도 프레임으로 구성했다. 추가 음원은 44.1kHz 스테레오 PCM이다. 환경음과 종은 합성했고 패들 소리는 아래의 현장 녹음을 사용했다. NightRiver는 20초 반복, Crossing은 6초 한 번이다. 기존 일반 사운드 표와 별개로 프리팹이 참조한다.
- 카메라 중심에 프리팹을 두고 16:9 직교 카메라의 Size를 3.6으로 맞추면 320×180 격자가 화면을 채운다. 25 PPU, 좌상단 피벗, Point, 밉맵 끔, 정수 픽셀 좌표를 사용한다. 타이틀용 SpriteRenderer의 정렬 순서는 0~77이다. 실제 씬 및 메뉴 입력은 Phase 1에서 연결한다.
- 재생기 하나가 그림과 소리를 조율한다. 입항 시각이나 프레임을 바꿀 때 게임 상태 코드를 고칠 필요가 없도록 재생 데이터와 표현을 분리했다. Harbor.json의 frames.values는 조각 번호·왼쪽·위·불투명도 순이다. 같은 데이터를 로컬 HTML용 HarborTimeline.js에도 내보낸다. 원본을 수정하면 둘을 함께 갱신한다.
- Awake에서 JsonUtility.FromJson으로 한 번 읽고 SpriteRenderer를 최대 동시 사용 수인 78개만 생성해 재사용한다. Update는 AudioSettings.dspTime으로 20fps의 표시 번호를 구하고 번호가 같으면 즉시 반환한다. PlayScheduled는 두 AudioSource의 시작 시각을 맞춘다. OnDisable에서 두 소리를 중지한다. 실제 기기의 오디오 비활성화, 앱 전환과 믹서 음량은 Phase 1에서 추가 검증한다.
- 편집 모드의 임시 프리뷰 씬에서 프리팹의 520프레임, 총 36,862개 조각 표시 명령의 이름·순서·좌표·불투명도와 미사용 레이어 숨김을 대조했다. 26·46·606초에서 모두 120번 프레임으로 돌아갔다. Edge에서 26초 이상 연속 재생해 입항음 종료와 환경음 반복, 건너뛰기·음소거·정지·개별 프레임·동작 줄이기·390px 표시를 확인했다. 27초 MP4의 합산 피크는 −7.8 dBFS였다. Unity Play 모드와 게임 빌드, 실제 청감은 검증 대기다.

## 범위와 출처

| 폴더 | 구성 | 출처 및 사용 기준 |
|---|---|---|
| [Art](../../Assets/AfterRiver/Art) | 정지 PNG 25개 | 배경 2개는 생성 원화를 320×180 격자와 제한 팔레트로 정리했다. 사공과 물건·장비·기억·UI 등 23개는 [픽셀 좌표와 색상표](PixelSprites.json)에서 직접 그렸다. 이전 25개 파일명·GUID를 유지했다. |
| [Animation](../../Assets/AfterRiver/Animation) | PNG 시트, 애니메이션 클립, 아틀라스 정의 | 사공의 대기 동작 8장. 숨을 쉬며 눈을 감고, 띠 끝은 시차를 두고 움직인다. |
| [Audio](../../Assets/AfterRiver/Audio) | WAV 17개 | 이 프로젝트용으로 파형과 잡음을 합성했다. 효과음 15개는 단일 채널, 환경음과 배경곡은 각각 32초 스테레오다. 외부 샘플과 음악을 쓰지 않았다. |
| [Data](../../Assets/AfterRiver/Data) | JSON 10개, 71행 | 저승 인양소 게임 기획서·화면 설계서 v2와 HTML 시연에서 항해 수치·배치·대사를 옮겼다. 그림·음원 키 및 제안 음량을 함께 정의했다. |
| [Fonts](../../Assets/AfterRiver/Fonts) | TTF 1개, 라이선스 1개 | Galmuri11 v2.40.4, Copyright © 2019–2025 Lee Minseo (quiple). [프로젝트](https://github.com/quiple/galmuri) · [버전별 원본](https://github.com/quiple/galmuri/tree/v2.40.4) · [SIL OFL 1.1 원문](../../Assets/AfterRiver/Fonts/Galmuri-OFL.txt). 원본 폰트를 수정하지 않았다. 배포 시 저작권·라이선스도 함께 넣고 최종 빌드에서 포함 여부를 검사한다. |

## 화면 조립 기준

[타이틀 조합](TitlePreview.png) · [인양 조합](BoardPreview.png) · [아이콘 모음](SpritePreview.png)

[입항과 정박 GIF](TitleIdle.gif) · [프레임 미리보기](IdlePreview.png) · [이전 아이콘](Previous/SpritePreview.png)

검토 페이지에서 타이틀과 인양 화면을 전환하고 제목 숨기기·배경만 보기 또는 이전 버전 보기로 비교한다. 프레임을 선택하면 해당 동작을 확인할 수 있다. 검토 페이지의 손글씨 도트 로고와 밧줄은 배치 예시다.

- 논리 해상도는 320×180이다. 좌표는 왼쪽 위 기준이며 가로세로 비율을 유지한다. 배경은 2배로 저장해 640×360이다. 사공은 32×40, 아이콘은 32×32에서 작업했다. 정지 사공은 4배인 128×160, 자석은 2배인 64×64, 나머지 21개는 4배인 128×128 PNG다. 투명 영역은 색상표에서 마침표로 표시한다.
- 타이틀에서는 사공이 32×40 크기로 배와 함께 이동하고 정박 후 (152, 87) 부근에서 상하로 흔들린다. 인양 화면에서는 부두 위 (197, 15)에 20×26으로 보인다. 자석은 (142, 43)에 32×32 크기로 놓고 도르래의 가로 158 위치에서 줄을 잇는다.
- 25개 모두 Point 필터, 중앙 피벗, 밉맵 끔이다. 기존 정지 사공의 100 PPU와 애니메이션의 25 PPU를 구분한다. 둘 다 실제 크기는 1.28×1.6 Unity 단위다. TMP 폰트·UI 해상도와 실제 조합 검증은 Phase 1에서 한다.

## 프레임과 아틀라스

- [FerrymanIdle.png](../../Assets/AfterRiver/Animation/FerrymanIdle.png)는 256×40 한 장이다. Multiple 모드에서 왼쪽부터 32×40씩 8개로 잘랐다. 프레임 이름은 `FerrymanIdle_00`부터 `FerrymanIdle_07`이다. 중앙 피벗은 (16, 20)이며 아래쪽 발 위치는 고정한다.
- [FerrymanIdle.anim](../../Assets/AfterRiver/Animation/FerrymanIdle.anim)은 루트 SpriteRenderer의 `m_Sprite`를 바꾼다. 초당 8틱, 총 20틱(2.5초)으로 반복한다. 각 프레임 시작 틱은 0·3·5·6·7·10·14·18이다. 마지막 19틱에는 마지막 장을 한 번 더 지정해 길이를 유지했다. 앞으로 씬에 연결할 때는 SpriteRenderer와 Animator를 같은 오브젝트에 두고 이 클립을 대기 상태로 연결한다. uGUI Image는 대상 컴포넌트가 다르므로 별도 바인딩이 필요하다.
- [Ferryman.spriteatlasv2](../../Assets/AfterRiver/Animation/Ferryman.spriteatlasv2)는 시트의 패킹 대상과 Point·패딩 4·회전 끔·Tight Packing 끔을 정의한다. 프로젝트의 Sprite Packer 모드는 기존 Disabled로 유지했다. 현재 패킹된 스프라이트는 0개이며 애니메이션은 원본 시트로 재생한다. 묶을 시트가 늘어나면 배칭·메모리를 측정하고 패킹 여부를 정한다.
- [Unity Sprite Atlas](https://docs.unity3d.com/6000.0/Documentation/Manual/sprite/atlas/atlas-landing.html) · [오브젝트 참조 키프레임](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AnimationUtility.SetObjectReferenceCurve.html)

## 소리 재생 기준

`AudioCues.json`의 `bus`, `volume`, `loop`는 구현 시 사용할 제안값이다. Unity 임포터는 긴 루프를 Streaming/Vorbis, 작은 효과음을 Decompress On Load/PCM으로 가져온다. 재생 반복은 구현에서 AudioSource에 설정한다. 검토 페이지는 원본 WAV를 재생한다. Windows 빌드에서 압축 후 경계의 클릭과 음량을 다시 듣는다.

- `RiverLoop`는 물결, `LanternsLoop`는 배경곡이다. 검토 페이지에서는 하나씩 비교하고 게임에서는 환경음과 음악을 분리해 조절한다.
- Select·Confirm은 UI, Lower·Attach는 인양 시작과 연쇄, 물건별 음원은 최초 흡착, Snap·Warning은 실패와 위험에 쓴다. Bank·Equip·Quest·Horn·Memory는 입금·장착·의뢰·출항·기억 획득에 연결한다.
- 파일명은 다른 폴더에서 중복될 수 있다. 예를 들어 `Art/Bell.png`와 `Audio/Bell.wav`가 있다. 유형별 키로 조회하고 확장자를 뺀 전역 단일 키로 합치지 않는다.

## 테이블 계약

루트는 `schemaVersion`과 `rows`다. `id`는 같은 표에서 고유한 양의 정수이며, 행 순서와 표시명은 ID가 아니다. 삭제된 ID는 재사용하지 않는다. 데이터는 Unity의 TextAsset에 연결하고 초기화 시 딱 한 번 검증한다. `Resources.LoadAll`이나 파일 경로 검색을 매 프레임 하지 않는다. `Assets` 안의 파일은 소스이므로 실제 빌드에 포함하려면 이후 씬이나 인스펙터 참조가 필요하다.

| 표 | 행 | 핵심 규칙 |
|---|---:|---|
| RunRules | 1 | 한도 7, 3열 6층, 네 번 인양, 안개 칸 수, 50냥 교체와 연쇄 간격. `bonusHalfSteps` 1은 배율 +0.5다. |
| Items | 5 | ID 1~4는 엽전·방울·금비녀·닻이다. 확률 합은 100이다. 구명줄 5는 구조 전용, 안개는 은닉 속성이다. |
| Equipment | 7 | 강선만 최대 네 번 중첩한다. `value`는 효과별 값이다. 닻갈이는 무게 2와 `secondaryValue` 가격 30냥을 함께 쓴다. `resetScope`는 판·인양·밤 단위를 구별한다. |
| Nights | 5 | 목표 290·370·455·540·630냥과 세 유품 ID, 사공 대사, 안내, 작업대 사용 여부를 정의한다. |
| Boards | 2 | 연습 18칸·구조 12칸을 왼쪽 위부터 행 우선으로 펼쳤다. `itemIds`와 `mistFlags`는 같은 인덱스다. 첫 실전 인양은 연습의 `fixedStartingRows`만 복사하고 나머지는 추첨한다. |
| Prologue / Memories / Endings | 3씩 | 서막 대사와 기억 보상, 귀환·구조·재시작 결말이다. 보상은 출항 당시 기억 수로 제한한다. |
| Sprites / AudioCues | 25 / 17 | 유형별 파일 키, 표시명, 화면 분류 또는 재생 채널을 담는다. |

## Phase 0 검사 기록

- 3차본은 15종의 좌우 불투명 영역을 중심축에서 비교했다. 대칭 판정은 형태를 기준으로 한다. 사공의 청록색 눈과 붉은 띠, 물건의 반사광과 비대칭 장식은 그대로 살린다. 이름표와 끊어진 밧줄에 인접 아이콘의 픽셀이 들어오지 않는지 확인했다.

- Unity 6000.7.1f1 편집 모드에서 25 Sprite, 17 AudioClip, 10 TextAsset, 1 Font를 읽었다. 기존 리소스 54개 외에 사공 시트·클립·아틀라스 정의가 추가됐다. 임시 프리뷰 씬의 Animator와 PlayableGraph로 20틱을 샘플링해 00011234445555666677 순서와 8장의 피벗을 확인했다.
- PNG 크기·투명도, 음원 채널·44.1kHz/16bit·길이·피크·루프 양 끝의 샘플 차이, TTF의 한글 251자, JSON 형식·참조 키를 확인했다. 기획 수치로 24·81·108·135냥, 여유 2의 과적 28%, 다섯 밤 지원 예시 1,873냥을 대조했다.
- Edge에서 이미지 26개 표시 위치와 표 10종, 배경곡 재생·정지, 줄 끊김 재생, 390px 너비의 문서 가로 넘침을 확인했다. 사용자 검증은 아직 대기 중이다.
- 범위는 첫 구현용 기본 세트다. 최종 애니메이션·파티클, 게임 UI 연결, 빌드에서의 재생과 밸런스는 이후 Phase에서 확인한다.

## 타이틀 제작 원본

[프레임과 아틀라스](Source/BuildHarbor.cjs) · [입항 효과와 환경음](Source/BuildHarborAudio.py)

프로젝트 루트에서 아래 명령으로 작업 폴더에 출력한다. Node.js에서 pngjs 7.0.0, Python에서 NumPy 2.3.5를 사용했다. 두 도구는 제작 전용이며 Unity 실행이나 HTML 검토에는 필요하지 않다.

```powershell
node Docs/Phase0/Source/BuildHarbor.cjs . Temp/HarborReview
python Docs/Phase0/Source/BuildHarborAudio.py Temp/HarborReview
```

그림 입력은 RiverTitle.png와 FerrymanIdle.png다. 입항음에는 Source/Paddle 폴더의 네 녹음도 필요하다. 결과 PNG, JSON, WAV 2개와 브라우저용 JS의 해시가 현재 배포본과 같은지 별도 폴더에서 확인했다. 시트 구성이 바뀌면 Harbor.json의 조각 이름과 영역을 기준으로 Unity의 Sprite Editor 분할과 프리팹 배열을 함께 갱신한다. 문서용 GIF와 MP4는 별도 캡처본이다.
