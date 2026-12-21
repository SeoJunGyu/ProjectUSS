using AfterRiver.Practice;
using AfterRiver.Saves;
using UnityEngine;
using UnityEngine.UI;

namespace AfterRiver.Presentation
{
    public sealed partial class VoyageController
    {
        [Header("대화와 정산")]
        [SerializeField] private Text speaker, dialogue, advanceLabel;
        [SerializeField] private Text resultTitle, payout, breakdown, explanation;
        [SerializeField] private Image seal;
        [SerializeField] private Sprite ledger, lantern;
        [Header("인양판")]
        [SerializeField] private Button[] cells;
        [SerializeField] private Button lower, recover;
        [SerializeField] private Text[] captions, marks, costs, belowLabels;
        [SerializeField] private Image[] icons, rims, below, pips;
        [SerializeField] private Sprite[] treasures;
        [SerializeField] private Sprite mistIcon;
        [SerializeField] private Text floorLabel, cargo, multiplier, weight, total, nextFloor, task, preview, keys;
        [SerializeField] private RectTransform magnet, rope;
        [SerializeField] private UiStatusBadge status;

        [SerializeField] private PracticeWater water;
        [SerializeField] private Text primaryLabel;
        private static readonly string[] LastHints = { "한도 초과", "안개  × 2", "공개  × 1" };
        private bool animating;
        private bool attached;
        private float elapsed;
        private float anchorX;
        private Haul pending;

        private void ShowPrologue()
        {
            var line = rules.GetLine(State.step);
            chapter.text = $"서막    /    안개 앞의 선택      {State.step} / 3";
            speaker.text = line.speaker;
            dialogue.text = line.line;
            advanceLabel.text = Step == VoyageStep.Warning ? "연습 시작    >" : "다음    >";
        }

        private string Objective() => Step switch
        {
            VoyageStep.Coins => "왼쪽 엽전 두 개 중 하나를 고르세요.",
            VoyageStep.Hairpin => "가운데 금비녀를 고르세요.",
            _ => "지금 회수하거나 방울을 하나 더 건지세요."
        };

        private void ShowBlocked(VoyageCommand command)
        {
            status.SetStatus(Step == VoyageStep.Bells && command == VoyageCommand.Left ? UiRole.Danger : UiRole.Disabled);
            preview.text = command switch
            {
                VoyageCommand.Lower => "먼저 인양할 칸을 고르세요.",
                VoyageCommand.Recover => "금비녀까지 건지면 회수할 수 있습니다.",
                _ => Step == VoyageStep.Bells ? "닻은 무게 한도를 넘습니다." : "연습 중에는 안내된 물건만 고를 수 있습니다."
            };
            if (State.selectedColumn >= 0)
            {
                task.text = $"기존 {State.selectedColumn + 1}번 칸이 선택된 상태입니다.";
            }
            sound.PlayOneShot(warning, 0.18f);
        }

        private void ShowPractice()
        {
            var state = State;
            int floor = PracticeRules.Floor(state);
            int column = state.selectedColumn;
            bool canLower = rules.CanChoose(floor, column);
            bool canRecover = Step == VoyageStep.Bells;
            chapter.text = $"인양 연습    /    {floor + 1}층";
            floorLabel.text = $"연습   {floor + 1} / 3";
            cargo.text = floor switch
            {
                0 => "빈 자석",
                1 => "엽전  2개",
                _ => "엽전  2개\n금비녀  1개"
            };
            multiplier.text = $"기본값   {state.basePrice}냥\n배율      × {1 + state.bonusHalfSteps * 0.5f:0.0}";
            weight.text = $"{state.mass} / {rules.Rules.baseCapacity}";
            total.text = $"{PracticeRules.Amount(state)}냥";
            status.SetStatus(UiRole.Safe);
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].color = i < state.mass ? UiTheme.Get(UiRole.Accent, Color.white) : new Color32(57, 78, 100, 255);
            }

            var group = canLower ? rules.CalculateHaul(floor, column) : default;
            for (int i = 0; i < cells.Length; i++)
            {
                bool selected = canLower && i >= group.first && i < group.first + group.count;
                bool allowed = rules.CanChoose(floor, i);
                var item = rules.ItemAt(floor, i);
                bool mist = rules.IsMist(floor, i);
                icons[i].sprite = mist ? mistIcon : treasures[item.id - 1];
                captions[i].text = mist ? "안개 방울" : item.name;
                costs[i].text = $"무게 {item.mass}   ·   {item.price * (mist ? rules.Rules.mistPriceMultiplier : 1)}냥";
                marks[i].text = $"{i + 1}    " + (selected ? "선택" : allowed ? "선택 가능" : "선택 불가");
                var color = UiTheme.Get(selected ? UiRole.Selected : allowed ? UiRole.Accent : UiRole.Disabled, Color.white);
                marks[i].color = color;
                rims[i].color = selected ? color : new Color32(63, 91, 122, 255);
                icons[i].color = allowed ? Color.white : new Color32(137, 147, 165, 255);
                below[i].gameObject.SetActive(!canRecover);
                if (!canRecover)
                {
                    bool fog = rules.IsMist(floor + 1, i);
                    var next = rules.ItemAt(floor + 1, i);
                    below[i].sprite = fog ? mistIcon : treasures[next.id - 1];
                    belowLabels[i].text = fog ? "안개" : next.name;
                }
                else
                {
                    belowLabels[i].text = LastHints[i];
                }
            }

            nextFloor.text = canRecover ? "마지막 선택" : "다음 층";
            lower.interactable = canLower;
            recover.interactable = canRecover;
            task.text = canLower ? "선택한 짐을 건지려면 내려가기를 누르세요." : Objective();
            if (canLower)
            {
                var prediction = rules.Preview(state);
                preview.text = $"{(group.mist ? "안개 속 " : "")}{group.item.name} {group.count}개    무게 +{group.mass}    예상 {PracticeRules.Amount(prediction)}냥";
            }
            else
            {
                preview.text = floor switch
                {
                    0 => "같은 물건이 붙어 있으면 함께 건져요. 배율 +0.5",
                    1 => "금비녀는 무게 3입니다. 건진 뒤 회수할 수 있어요.",
                    _ => "연습용 안개 속에는 값이 두 배인 방울이 있어요."
                };
            }
            keys.text = (Settings.numberKeys ? "1, 2, 3 또는 클릭으로 선택" : "클릭으로 선택") +
                (Settings.enterConfirm ? "    Enter 인양" : "") + (canRecover && Settings.rightClickRecover ? "    우클릭 회수" : "");
            anchorX = 640 + (canLower ? column - 1 : 0) * 198;
            PlaceMagnet(0);
        }

        private void BeginHaul(VoyageProgress before)
        {
            pending = rules.CalculateHaul(PracticeRules.Floor(before), before.selectedColumn);
            if (Settings.reduceMotion)
            {
                PlayAttachment();
                if (Step == VoyageStep.Result)
                {
                    sound.PlayOneShot(bank, 0.28f);
                }
                ShowStep();
                return;
            }

            lower.interactable = recover.interactable = false;
            elapsed = 0;
            attached = false;
            animating = true;
            sound.PlayOneShot(lowerSound, 0.28f);
        }

        private void PlayAttachment()
        {
            var clip = pending.item.iconKey switch
            {
                "Coin" => coin,
                "Hairpin" => hairpin,
                _ => bell
            };
            sound.PlayOneShot(clip, 0.38f);
        }

        private void PlaceMagnet(float drop)
        {
            float y = 142 + Mathf.Round(drop);
            magnet.anchoredPosition = new Vector2(anchorX - 33, -y);
            rope.anchoredPosition = new Vector2(anchorX - 2, -80);
            rope.sizeDelta = new Vector2(4, y - 72);
        }

        private void Update()
        {
            if (!boardPage.activeSelf || Settings.reduceMotion || helpPage.activeSelf)
            {
                return;
            }
            water.Animate(Time.unscaledTime);
            if (!animating)
            {
                PlaceMagnet(4 * Mathf.Sin(Time.unscaledTime * 2.3f));
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float lift = Mathf.SmoothStep(0, 1, (elapsed - 0.34f) / 0.36f);
            PlaceMagnet(105 * (Mathf.SmoothStep(0, 1, elapsed / 0.3f) - lift));
            if (!attached && elapsed >= 0.3f)
            {
                attached = true;
                PlayAttachment();
            }
            for (int i = 0; i < pending.count; i++)
            {
                var icon = icons[pending.first + i].rectTransform;
                float t = Mathf.SmoothStep(0, 1, (elapsed - 0.3f - i * rules.Rules.chainIntervalSeconds) / 0.32f);
                icon.anchoredPosition = new Vector2(56 + (anchorX - (442 + (pending.first + i) * 198)) * t, -39 + 108 * t);
            }
            if (elapsed < 0.75f)
            {
                return;
            }

            animating = false;
            foreach (var icon in icons)
            {
                icon.rectTransform.anchoredPosition = new Vector2(56, -39);
            }
            if (Step == VoyageStep.Result)
            {
                sound.PlayOneShot(bank, 0.28f);
            }
            ShowStep();
        }

        private void ShowPracticeResult()
        {
            var state = State;
            chapter.text = "인양 연습    /    계량대";
            seal.sprite = ledger;
            resultTitle.text = "연습 인양 완료";
            payout.text = $"{PracticeRules.Amount(state)}냥";
            breakdown.text = $"기본값 {state.basePrice}냥   ×   {1 + state.bonusHalfSteps * 0.5f:0.0}배     ·     무게 {state.mass} / {rules.Rules.baseCapacity}";
            explanation.text = $"연습으로 건진 짐은 강에 돌려보냈습니다.\n첫째 밤은 수입 0냥, 남은 기회 {rules.Rules.attemptsPerNight}회로 시작합니다.";
            primaryLabel.text = "첫째 밤으로   >";
        }

        private void ShowNightBrief()
        {
            chapter.text = "첫 항해    /    첫째 밤";
            seal.sprite = lantern;
            resultTitle.text = rules.FirstNight.label + "   ·   " + rules.FirstNight.title;
            payout.text = $"0 / {rules.FirstNight.fare}냥";
            breakdown.text = $"인양  1 / {rules.Rules.attemptsPerNight}회     ·     무게 한도 {rules.Rules.baseCapacity}";
            explanation.text = $"첫째 밤에는 {rules.Rules.attemptsPerNight}번 안에 뱃삯 {rules.FirstNight.fare}냥을 모아야 합니다.\n이번 버전은 첫째 밤 안내까지 진행할 수 있습니다.";
            primaryLabel.text = "타이틀로   >";
        }
    }
}
