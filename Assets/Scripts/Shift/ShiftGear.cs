using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Harvest;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private GameObject smithy, corkPanel, promotion;
        private Text forgeTitle, forgeCash, forgeNote, forgeBack, corkNote, corkSummary;
        private Toggle riverRepeat, bottleRepeat;
        private Text repeatLabel;
        private string BottleAction => state.lastBottleOpen ? "마개 열기" : "그대로 인계";
        private Text promotionTitle, promotionDetail, promotionSeal;
        private readonly Text[] gearNames = new Text[5], gearPrices = new Text[5], outcomes = new Text[3];
        private readonly RectTransform[] gearRows = new RectTransform[5];
        private readonly Image[] pips = new Image[10];
        private float hammerTime, sealTime;
        private int struck = -1;
        private AudioClip hammer, escapeWind, appointment, lastBell, parting;

        private void BuildGear()
        {
            hammer = Resources.Load<AudioClip>("FirstShift/ForgeStrike");
            escapeWind = Resources.Load<AudioClip>("FirstShift/EscapeWind");
            appointment = Resources.Load<AudioClip>("FirstShift/Appointment");
            lastBell = Resources.Load<AudioClip>("FirstShift/LastBell");
            parting = Resources.Load<AudioClip>("FirstShift/Blade");
            smithy = Overlay("Smithy");
            var page = Frame(smithy.transform, "Anvil", 640, 360, 1096, 636).transform;
            forgeTitle = Label(page, "SmithHeading", "", 212, 54, 362, 32, Gold, 60);
            forgeCash = Label(page, "SmithWallet", "", 891, 54, 360, 21, Mint);
            Label(page, "CraftRule", "장비는 물품 칸을 쓰지 않고 다음 날에도 유지됩니다. 새 출근을 시작하면 초기화됩니다.", 548, 103, 1008, 18, paper);
            string[] tips =
            {
                "한 번에 직접 담을 수 있는 영혼이 4명 → 5명 → 6명으로 늘어납니다.",
                "같은 무늬를 셋 연속으로 담으면 주변 영혼을 2명 → 4명 더 데려옵니다.",
                "초승달·마름모·별을 모두 담으면 주변에서 2명 → 4명 더 데려옵니다.",
                "마개를 열기 전에 8명 이상 모이면 자동으로 2명 → 4명을 더 모읍니다.",
                "열면 75%로 인원이 두 배가 됩니다. 실패하면 모두 도망갑니다.\n2단계에서는 실패해도 절반을 지킵니다. 홀수는 내림합니다."
            };
            for (int i = 0; i < gearRows.Length; i++)
            {
                int index = i;
                var row = Box(page, "Equipment" + i, 548, 174 + i * 78, 1026, 70,
                    Pref.highContrast ? Color.black : new Color32(14, 42, 54, 255)).rectTransform;
                gearRows[i] = row;
                gearNames[i] = Label(row, "GearName" + i, "", 102, 26, 190, 19, Gold);
                for (int level = 0; level < 2; level++)
                    pips[2 * i + level] = Box(row, "Level", 75 + 55 * level, 52, 49, 5, quiet);
                Label(row, "GearRule" + i, tips[i], 516, 35, 635, 16, paper, 64).alignment = TextAnchor.MiddleLeft;
                gearPrices[i] = ButtonAt(row, "Upgrade" + i, "", 919, 35, 180, () => UpgradeGear(index));
            }
            forgeNote = Label(page, "ForgeNote", "", 548, 548, 1030, 18, Mint);
            forgeBack = ButtonAt(page, "ForgeBack", "장터로", 548, 594, 264, CloseSmithy);
            BuildCork();
            BuildPromotion();
        }

        private void OpenSmithy()
        {
            if (step != Step.Ready && !CanShop || preview || closing || state.IsChoosing) return;
            smithy.SetActive(true);
            inputFrame = Time.frameCount;
            RefreshGear();
            forgeNote.text = step == Step.Market ? "강화 비용은 보유 명전에서 즉시 차감됩니다.   ·   각 장비는 2단계까지 강화할 수 있습니다." :
                "장터의 대장간에서 장비를 강화할 수 있습니다.";
        }

        private void RefreshGear()
        {
            bool shop = step == Step.Market;
            forgeTitle.text = shop ? "삼도천 대장간" : "차사의 장비";
            forgeCash.text = "보유 명전   " + state.wallet + "닢";
            forgeBack.text = shop ? "장터로" : "강가로";
            for (int i = 0; i < gearRows.Length; i++)
            {
                int level = state.gearLevels[i];
                var gear = data.gear[i];
                gearNames[i].text = gear.name + "   " + level + "단계";
                for (int j = 0; j < 2; j++)
                    pips[2 * i + j].color = level > j ? Gold : new Color32(60, 79, 92, 255);
                int price = level == 2 ? 0 : gear.cost[level];
                gearPrices[i].text = level == 2 ? "강화 완료" : !shop ? $"다음 단계 {price}닢" :
                    price > state.wallet ? $"{price}닢 · 잔액 부족" : $"강화  {price}닢";
                gearPrices[i].color = level == 2 ? Mint : price > state.wallet ? Danger : paper;
                gearPrices[i].transform.parent.GetComponent<Button>().interactable = shop && level < 2;
            }
        }

        private void UpgradeGear(int index)
        {
            if (step != Step.Market || !smithy.activeSelf || inputFrame == Time.frameCount || struck >= 0) return;
            var gear = data.gear[index];
            int level = state.gearLevels[index];
            if (level >= 2) return;
            int cost = gear.cost[level];
            if (state.wallet < cost)
            {
                forgeNote.text = $"{gear.name} 강화에 {cost - state.wallet}닢이 더 필요합니다.";
                return;
            }
            if (!SaveProgress(marketRules.Upgrade(state, index))) return;
            RefreshStall();
            RefreshGear();
            forgeNote.text = $"{gear.name} {level + 1}단계 완성   ·   {cost}닢 사용   /   잔액 {state.wallet}닢";
            Play(hammer, .54f);
            if (!Motion) return;
            struck = index;
            hammerTime = 0;
        }

        private void UpdateSmithy(float dt)
        {
            if (struck < 0) return;
            hammerTime += dt;
            float t = Mathf.Clamp01(hammerTime / .38f);
            gearRows[struck].localScale = Vector3.one * (1 + .034f * Mathf.Sin(t * Mathf.PI));
            if (t >= 1) struck = -1;
        }

        private void CloseSmithy()
        {
            if (struck >= 0) gearRows[struck].localScale = Vector3.one;
            struck = -1;
            smithy.SetActive(false);
            inputFrame = Time.frameCount;
        }

        private Toggle BuildRepeatToggle(Transform parent, string id, float x, float y, out Text caption, bool compact = false)
        {
            float width = compact ? 182 : 600;
            float height = compact ? 38 : 44;
            var row = Box(parent, id, x, y, width, height, Pref.highContrast ? Color.black : new Color32(14, 42, 54, 255));
            row.raycastTarget = true;
            var square = Frame(row.transform, "CheckBox", compact ? 19 : 26, height / 2, 26, 26);
            var check = Label(square.transform, "Tick", "V", 13, 13, 24, 18, Mint, 24);
            caption = Label(row.transform, id + "Label", "", compact ? 107 : 319, height / 2,
                compact ? 138 : 538, compact ? 16 : 17, paper, height);
            caption.alignment = TextAnchor.MiddleLeft;
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = row;
            toggle.graphic = check;
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.onValueChanged.AddListener(SetRepeatChoice);
            return toggle;
        }

        private void RefreshRepeatChoice()
        {
            bool visible = !preview && state.gearLevels[4] > 0;
            riverRepeat.gameObject.SetActive(visible);
            banner.anchoredPosition = At(visible ? 610 : 640, 557);
            banner.sizeDelta = new Vector2(visible ? 913 : 973, 38);
            riverRepeat.SetIsOnWithoutNotify(state.repeatBottleChoice);
            bottleRepeat.SetIsOnWithoutNotify(state.repeatBottleChoice);
            repeatLabel.text = state.repeatBottleChoice && !state.IsChoosing ? BottleAction + " 반복" : "마개 선택 반복";
        }

        private void SetRepeatChoice(bool repeat)
        {
            if (preview || closing || state.gearLevels[4] == 0 || (step != Step.Ready && step != Step.Bottle))
            {
                RefreshRepeatChoice();
                return;
            }
            var next = state.Copy();
            next.repeatBottleChoice = repeat;
            if (SaveProgress(next))
            {
                Play(seal, .13f);
                if (step == Step.Ready)
                    guide.text = !repeat ? "인양할 때마다 마개를 열지 묻습니다." :
                        state.lastBottleOpen ? "자동으로 마개를 엽니다. 실패 확률은 25%입니다." : "마개를 열지 않고 그대로 인계합니다.";
            }
            RefreshRepeatChoice();
        }

        private void BuildCork()
        {
            corkPanel = Overlay("CorkChoice");
            var page = Frame(corkPanel.transform, "BottlePage", 640, 360, 934, 552).transform;
            Art(page, bottle, 112, 73, 84, 84);
            Label(page, "CorkTitle", "도깨비 마개를 여시겠습니까?", 467, 54, 686, 30, Gold, 60);
            corkSummary = Label(page, "InBottle", "", 467, 111, 812, 19, paper);
            string[] captions = { "그대로 인계", "개방 성공  75%", "개방 실패  25%" };
            for (int i = 0; i < 3; i++)
            {
                var box = Frame(page, "Forecast", 183 + i * 284, 221, 260, 128).transform;
                Label(box, "Chance", captions[i], 130, 35, 248, 20, i == 2 ? Danger : Mint);
                outcomes[i] = Label(box, "Payout" + i, "", 130, 85, 253, 24, paper, 56);
            }
            corkNote = Label(page, "Risk", "", 467, 329, 876, 18, paper, 68);
            ButtonAt(page, "KeepBottle", "그대로 인계", 193, 407, 250, () => ChooseBottle(false));
            ButtonAt(page, "OpenBottle", "마개 열기", 467, 407, 250, () => ChooseBottle(true)).color = Gold;
            ButtonAt(page, "SaveBottle", "저장 후 타이틀", 741, 407, 250, Exit);
            bottleRepeat = BuildRepeatToggle(page, "BottleRepeat", 467, 465, out var caption);
            caption.text = "이번 선택 반복   ·   강가 오른쪽에서 해제";
            Label(page, "FixedRoll", "다시 접속해도 이 병의 영혼과 추첨 결과는 유지됩니다.", 467, 515, 865, 16, quiet);
        }

        private void ShowBottle()
        {
            rules.Prepare(state);
            step = Step.Bottle;
            inputFrame = Time.frameCount;
            corkPanel.SetActive(true);
            RefreshRepeatChoice();
            ClearEstimate();
            for (int i = 0; i < 3; i++)
            {
                var haul = rules.Forecast(state, (BottleChoice)i);
                outcomes[i].text = haul.chains > 0 ? $"{haul.collected}명  {haul.Pay}닢\n{haul.chains}연쇄 포함" : $"{haul.collected}명   {haul.Pay}닢";
                outcomes[i].fontSize = haul.chains > 0 ? 18 : 24;
                if (i == 0) corkSummary.text = $"직접 담은 넋 {rules.Count}명   +   장비로 모은 넋 {haul.gathered - rules.Count}명   /   남은 인양 {state.Remaining}회";
            }
            corkNote.text = (state.gearLevels[4] == 2 ? "실패하면 절반만 남습니다." : "실패하면 이번 병의 넋이 모두 달아납니다.") +
                $"   이미 번 {state.earnings}닢은 그대로입니다.\n어느 쪽을 선택해도 인양 기회 1회를 씁니다.";
        }

        private void ChooseBottle(bool open)
        {
            if (step != Step.Bottle || !state.IsChoosing || inputFrame == Time.frameCount) return;
            var haul = rules.Choose(state, open);
            if (!rules.TryCommit(state, haul, service))
            {
                corkNote.text = RetryHint;
                return;
            }
            corkPanel.SetActive(false);
        }
    }
}
