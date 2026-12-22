![저승 인양소 로고와 달빛 아래 나룻배에서 호리병으로 영혼을 거두는 저승사자](Docs/Portfolio/after-river-banner.png)

# 저승 인양소 · ProjectUSS

**하루 다섯 번의 인양으로 열나흘 동안 저승의 할당액을 채우는 2D 로그라이트입니다.** 강 위의 영혼을 드래그해 호리병에 담고, 납부 후 남은 품삯으로 장비와 물품을 마련합니다. 어떤 물품을 조합하느냐에 따라 한 번의 인양이 수십 번의 연쇄로 이어집니다.

**서준규 · 개인 프로젝트**<br>
Unity 6000.7.1f1 · C# · uGUI · AudioMixer · Unity Test Framework · Windows x64

## 내가 맡은 일

게임 규칙과 플레이 흐름을 설계하고 Windows 빌드를 직접 플레이하며 개선 과제를 정했습니다. AI 코딩 도구를 활용해 구현과 테스트를 진행했고, 수정 전후의 조작감과 화면을 확인하며 규칙을 조정했습니다.

| 첫 출근에서 배우는 조작 | 물품을 조합한 뒤의 인양 |
| --- | --- |
| ![첫날 연결할 네 영혼과 드래그 방향을 표시한 화면](Docs/Portfolio/first-haul.png) | ![5연쇄에서 주변 영혼 열 명이 호리병으로 모이는 화면](Docs/Portfolio/chain-05.png) |
| 첫 인양에서만 네 영혼을 순서대로 연결하도록 안내합니다. | 직전에 모은 영혼의 문양·빛·종류로 다음 연쇄를 판정합니다. |

- **인양과 성장**　[영혼 12종과 물품 42종](Assets/AfterRiver/Resources/FirstShift/Ferry.json)의 등장 시기와 발동 조건을 구성했습니다. 승진하면 장착 칸이 4칸에서 최대 6칸으로 늘어납니다.
- **저장과 복구**　[출근 기록 3칸](Assets/Scripts/Save/SaveSlots.cs)과 [중단·손상 기록 복원](Assets/Scripts/Save/SaveRecovery.cs#L181)을 구현했습니다. 14일 계약을 추가하면서 [기존 7일 기록의 종료 조건](Assets/Scripts/Save/ShiftProgress.cs#L38-L42)도 유지했습니다.
- **화면과 연출**　[공통 픽셀 UI](Assets/Scripts/UI/BlueLanternSkin.cs)와 [첫 만남 대화](Assets/Scripts/Shift/ShiftEncounters.cs), [강림차사 승계 장면](Assets/Scripts/Shift/ShiftSuccession.cs)을 구성했습니다.

## 플레이 테스트에서 발견하고 고친 문제

### 1. 조건이 맞는데 왜 세 번에서 연쇄가 끊길까?

물품 조합이 완성돼도 세 번째 연쇄에서 멈췄습니다. [이전 구현](https://github.com/SeoJunGyu/ProjectUSS/blob/518346bc7bd399cab1e6e31917f07bcf996e4fe5/Assets/Scripts/Harvest/HaulChains.cs#L8-L17)은 `ChainLimit = 3`을 연쇄 종료 조건과 연출 배열 크기에 함께 사용했습니다.

**제한을 풀기 전에 끝나지 않는 조합을 확인했습니다.** 문양 3종과 빛 3종의 연쇄 물품을 모두 장착한 상태에서 영혼 네 명을 담으면 같은 문양과 같은 빛이 각각 최소 한 쌍씩 나옵니다. 두 물품이 두 명씩 더 담으므로 다음에도 최소 네 명이 모입니다. 이때 연쇄가 끝날 때까지 한 프레임에서 계산하면 플레이어가 조작할 수 없게 됩니다.

한 번에 계산하는 양을 **최대 8회**로 나누고, 조건이 맞으면 다음 구간으로 이어지게 했습니다. 연쇄 자체에는 횟수 제한이 없습니다.

1. [`CollectChains`](Assets/Scripts/Harvest/HaulChains.cs#L55-L75)가 빈자리를 채우고 다음 발동 조건을 판정합니다. 구간이 끝나면 다음에 사용할 난수 상태를 남깁니다.
2. [`ContinuePayment`](Assets/Scripts/Shift/ShiftEffects.cs#L137-L152)가 이전 연출을 정리한 뒤 같은 배열을 다음 구간에 재사용합니다. 플레이어는 Space로 구간 연출을 넘기거나 우클릭·Esc로 확보한 금액을 정산할 수 있습니다.
3. [`ApplyHaul`](Assets/Scripts/Harvest/HaulRules.cs#L424-L446)은 누적 결과에서 이미 지급한 만큼을 빼고 차액만 반영합니다. 인양 기회는 첫 구간에만 차감합니다.

```csharp
long earnings = (long)before.earnings + haul.Pay - previous.Pay;
long delivered = (long)before.delivered + haul.collected - previous.collected;
```

| 검증한 상황 | 확인한 결과 |
| --- | --- |
| [마지막 인양에서 17연쇄가 발생](Assets/Tests/Harvest/Editor/ChainTests.cs#L85-L116) | 96명과 242닢이 추가됐습니다. 첫 구간에서 부족했던 할당액을 채워 최종 판정이 납부 가능으로 바뀌었습니다. |
| [끝나지 않는 조합을 128개 구간까지 실행](Assets/Tests/Harvest/Editor/ChainTests.cs#L119-L144) | 1,024연쇄 동안 인양 기회는 한 번만 사용했습니다. 매 구간 누적 인원과 품삯, 저장 데이터의 유효성을 검사했습니다. |

<details>
<summary>긴 연쇄의 소리와 화면을 어떻게 바꿨는지 보기</summary>

![15연쇄에서 호리병을 중심으로 금빛과 청록색 파동이 퍼지는 화면](Docs/Portfolio/chain-15.png)

기존에는 4연쇄가 되면 첫 번째 효과음으로 돌아가 상승감이 끊겼습니다. [3연쇄부터 마지막 효과음을 유지](Assets/Scripts/Shift/ShiftSuction.cs#L68-L73)하고, 5연쇄마다 잠시 빛을 모은 뒤 파동을 터뜨렸습니다. 인양 속도가 빨라져도 [강가가 흔들리는 시간](Assets/Scripts/Shift/ShiftSuction.cs#L281-L323)은 일정하게 유지합니다. 상단 정보는 고정하고 움직임 줄이기를 켜면 대기와 흔들림을 생략합니다.

[Windows에서 5·10·15연쇄와 중도 정산을 검사한 코드](Assets/Tests/Title/WeekPlayCheck.cs#L436-L496)

</details>

### 2. 튜토리얼에서 다른 영혼을 연결해도 통과했다

처음에는 지정한 경로를 따라야 조작을 배울 수 있지만, 두 번째 플레이부터는 같은 안내가 방해가 됐습니다. 그래서 **첫 인양의 성공 여부를 저장 기록에 남기고, 다시 배우기는 별도 선택으로 분리**했습니다.

- [경로 판정](Assets/Scripts/Harvest/HaulRules.cs#L204-L213)에서 네 칸의 순서를 검사하고, [인양 확정 시점](Assets/Scripts/Harvest/HaulRules.cs#L395-L410)에도 경로를 확인합니다. 틀려도 기회가 차감되지 않습니다.
- [저장 성공 후](Assets/Scripts/Save/SaveService.cs#L130-L152)에만 완료 상태가 적용됩니다. 이후에는 자유롭게 인양하고, [튜토리얼 다시 하기](Assets/Scripts/Title/TitleController.cs#L430-L431)를 선택하면 첫 안내부터 시작합니다.

[테스트](Assets/Tests/Harvest/Editor/HaulRulesTests.cs#L42-L79)에서 두 칸만 연결한 경우, 역순으로 연결한 경우, 올바른 경로를 그렸지만 저장에 실패한 경우를 각각 재현했습니다. 정상 저장 후에는 게임을 다시 열어 역순 인양도 가능한지 확인했습니다.

<details>
<summary>저장에 실패해도 튜토리얼과 기회가 유지되는지 검사한 코드</summary>

임시 파일이 이미 존재하는 상황을 만들어 저장을 실패시킨 뒤, 튜토리얼 완료 여부와 인양 횟수를 함께 확인했습니다.

```csharp
File.WriteAllText(busy, "busy");
Assert.IsFalse(rules.TryCommit(shift, rules.Preview(shift, empty), service));
Assert.IsFalse(service.Current.firstHaulComplete);
Assert.AreEqual(0, service.Current.shifts[0].actionId);
```

</details>

### 3. 교체할 물품을 고르는 순간 품삯이 차감됐다

물품을 비교하다가 실수로 구매가 확정되는 문제를 발견했습니다. [`PreviewExchange`](Assets/Scripts/Shift/ShiftMarket.cs#L163-L181)에서는 반납할 칸과 예상 비용만 보여 주고, **교체 버튼을 눌렀을 때만** [구매 규칙](Assets/Scripts/Harvest/MarketRules.cs#L141-L156)을 실행합니다. [저장에 성공한 뒤](Assets/Scripts/Shift/ShiftMarket.cs#L183-L205) 장착 화면을 갱신하고 효과음을 재생합니다.

[Windows 입력 테스트](Assets/Tests/Title/WeekPlayCheck.cs#L351-L366)에서 두 물품을 번갈아 선택한 뒤 취소해도 40닢이 유지됐습니다. 다시 열어 10닢짜리 물품의 교체를 확정했을 때만 30닢으로 바뀌었습니다.

### 4. 배경음악을 0%로 내려도 소리가 들렸다

음악만 끄고 노 젓는 소리와 버튼 효과음은 남길 수 있어야 했습니다. [전체·배경음악·효과음의 믹서 파라미터](Assets/Scripts/Title/TitleController.cs#L597-L620)를 분리했습니다. 0%에서는 믹서 값을 −80 dB로 낮추고 [해당 소스에 음소거](Assets/AfterRiver/TitleMotion/HarborOpening.cs#L68-L72)를 적용했습니다.

[오디오 검사](Assets/Tests/Title/TitlePlayCheck.cs#L149-L173)에서는 음악과 효과음이 각각 올바른 그룹에 연결돼 있는지, 음량 조합에 따라 각 소스의 `mute` 값이 달라지는지 확인합니다.

## 다음 개선 방향

- **영혼 등장일과 대화의 일치 여부 자동 검사**　첫날에 본 달토끼가 이튿날에야 말을 거는 문제를 고쳐, [첫날 호리병 안에서 나는 소리로 대화를 시작](Assets/Scripts/Shift/ShiftEncounters.cs#L28-L42)하게 했습니다. 현재 등장일은 데이터의 `firstDay`에, 대화는 날짜별 코드에 있습니다. 두 곳을 수정할 때 다시 어긋나지 않도록 각 영혼의 첫 대화일과 등장일을 비교하는 테스트를 추가할 계획입니다.
- **장기 연쇄를 반영한 경제 재검증**　7일차에 돈이 과하게 남아 계약을 열나흘로 늘리고 일별 할당과 시련을 조정했습니다. [기존 448판 측정](Docs/Phase12/README.md)은 3연쇄 제한이 있을 때의 결과입니다. 같은 시드에서 연쇄 조합과 품삯 조합의 일별 잔액, 정산 시점, 완주율을 다시 비교할 계획입니다.

## 실행과 검증

1. Unity Hub에서 **Unity 6000.7.1f1**로 프로젝트를 엽니다.
2. [AfterRiver 장면](Assets/Scenes/AfterRiver.unity)을 열고 Play를 누릅니다. 첫 출근을 시작해 왼쪽 위 네 영혼을 오른쪽으로 연결합니다.
3. Unity Test Runner의 EditMode에서 [인양·경제](Assets/Tests/Harvest/Editor)와 [저장·복구](Assets/Tests/Save/Editor) 테스트를 실행할 수 있습니다.

연쇄 연출을 반영한 버전에서 **편집기 테스트 131개**가 통과했습니다. Windows 개발 빌드에서는 17연쇄 자연 종료, 중도 정산, 움직임 줄이기, 도깨비 마개 선택을 [실제 입력으로 검증](Assets/Tests/Title/WeekPlayCheck.cs#L436-L512)했습니다.
