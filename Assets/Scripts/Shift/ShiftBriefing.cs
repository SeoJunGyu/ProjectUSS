using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Saves;
using AfterRiver.Harvest;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private GameObject briefing, reviewBriefing, secondDay, laterDay;
        private Text headline, goalText, dayTip;
        private readonly Text[] newNames = new Text[2], newRules = new Text[2];
        private readonly RawImage[] newcomers = new RawImage[2], patterns = new RawImage[2];
        private Text briefingNote, briefingAction;
        private const string PairExample = "연화령 → 꽃각시 순으로 담으면 두 조건을 모두 채웁니다.   3닢 + 2닢 + 수당 2닢 = 7닢";

        private Color MarkTint(int id) => (id % 3) switch
        {
            0 => Mint,
            1 => UiTheme.Get(UiRole.Danger, paper),
            _ => Gold
        };

        private void BuildBriefing()
        {
            reviewBriefing = ButtonAt(popup.transform, "ReviewDay", "오늘의 변화", 226, 143, 162, ShowBriefing).transform.parent.gameObject;
            briefing = Overlay("DayBriefing");
            var page = Window(briefing.transform, "DayPage", 640, 360, 1070, 592).transform;
            headline = Label(page, "NewDay", "이튿날   ·   마름모 무늬의 영혼이 나타났습니다", 535, 54, 1000, 29, Gold, 58);
            goalText = Label(page, "TodayGoal", $"오늘 할당  {data.quotas[1]}닢     /     인양 {ShiftProgress.DailyAttempts}회", 535, 104, 850, 21, paper);
            secondDay = Place(page, "MoonAndJewel", 535, 296, 1070, 592).gameObject;
            BuildMarkColumn(secondDay.transform, 282, 0, "첫날부터");
            BuildMarkColumn(secondDay.transform, 788, 1, "오늘 처음 등장");
            laterDay = Place(page, "NewSouls", 535, 296, 1070, 592).gameObject;
            for (int i = 0; i < 2; i++)
            {
                var card = Frame(laterDay.transform, "NewFace", 282 + i * 506, 249, 478, 215).transform;
                newcomers[i] = Art(card, atlas, 239, 61, 86, 86);
                patterns[i] = Art(card, marks[0], 167, 61, 32, 32);
                newNames[i] = Label(card, "NewName", "", 239, 131, 450, 22, paper);
                newRules[i] = Label(card, "NewRule", "", 239, 176, 450, 19, Gold);
            }
            trialBrief = Frame(page, "TrialBrief", 535, 249, 940, 190).gameObject;
            trialTitle = Label(trialBrief.transform, "TrialGoal", "", 470, 63, 910, 26, Gold);
            trialExplanation = Label(trialBrief.transform, "TrialExample", "", 470, 125, 912, 20, paper, 64);
            dayTip = Label(page, "MarkMeaning", "무늬는 영혼을 나누는 표식입니다. 같은 무늬는 같은 색으로 빛납니다.\n다른 무늬끼리도 함께 담을 수 있습니다. 무늬와 순서에 따라 추가 품삯을 받습니다.",
                535, 403, 1000, 20, paper, 82);
            briefingNote = Label(page, "PairExample", PairExample, 535, 478, 1010, 18, Gold);
            briefingAction = ButtonAt(page, "StartHauling", "인양 시작", 535, 540, 280, CloseBriefing, true);
        }

        private void BuildMarkColumn(Transform page, int x, int sign, string caption)
        {
            var panel = Frame(page, "SignGroup", x, 249, 482, 222).transform;
            Color tint = MarkTint(sign);
            Box(panel, "Band", 241, 2, 482, 4, tint);
            Art(panel, marks[sign], 79, 37, 28, 28).color = Pref.highContrast ? Color.white : tint;
            Label(panel, "GroupName", caption + "   ·   " + data.spirits[sign].symbol, 263, 37, 350, 22, tint);
            int y = 100;
            foreach (var spirit in data.spirits)
            {
                if (spirit.firstDay > 2 || spirit.col % 3 != sign) continue;
                Art(panel, halo, 58, y, 88, 76).color = tint * new Color(1, 1, 1, .45f);
                Art(panel, atlas, 58, y, 64, 64).uvRect = Cell(spirit.col, spirit.row);
                Label(panel, "Spirit" + spirit.col, $"{spirit.name}    기본 {spirit.@base}닢", 278, y - 15, 360, 20, paper);
                Label(panel, "Bonus" + spirit.col, spirit.rule, 278, y + 15, 362, 18, tint);
                y += 76;
            }
        }

        private void ShowBriefing()
        {
            trialBrief.SetActive(false);
            secondDay.SetActive(day == 2);
            laterDay.SetActive(day > 2);
            headline.text = day == 2 ? "이튿날   ·   마름모 무늬의 영혼이 나타났습니다" :
                day == 3 ? "3일차   ·   별 무늬가 새로 나타났습니다" : $"{day}일차   ·   오늘 처음 만나는 영혼";
            goalText.text = $"{state.Rank} 차사    /    오늘 할당 {state.Quota}닢    /    인양 {state.Remaining}회 남음";
            dayTip.text = day == 2 ? "무늬는 영혼을 나누는 표식입니다. 같은 무늬는 같은 색으로 빛납니다.\n다른 무늬끼리도 함께 담을 수 있습니다. 무늬와 순서에 따라 추가 품삯을 받습니다." :
                day == 3 ? "초승달·마름모·별을 한 병에 담아 보세요. 삼색 댕기를 강화하면 주변 넋도 함께 옵니다.\n정식 차사로 승진해 다섯 번째 물품 칸이 열렸습니다." :
                day == ShiftProgress.SecondPromotionDay ? "선임 차사로 승진해 여섯 번째 물품 칸이 열렸습니다.\n장군령은 현재 호리병의 한도까지 직접 담으면 2닢을 더 줍니다." :
                day == state.LastDay ? "마지막 근무입니다. 오늘 할당을 납부하면 수석 차사에 오릅니다.\n남은 명전은 오늘 할당에 쓸 수 없습니다." :
                "오늘부터 이 영혼도 강에 나타납니다. 다른 무늬와 섞어 담아도 됩니다.\n영혼 위에 마우스를 올려 수당 조건을 확인하세요.";
            int n = 0;
            foreach (var soul in data.spirits)
            {
                if (soul.firstDay != day) continue;
                newcomers[n].uvRect = Cell(soul.col, soul.row);
                patterns[n].texture = marks[soul.col % 3];
                patterns[n].color = state.HasLights || Pref.highContrast ? Color.white : MarkTint(soul.col);
                string light = state.HasLights ? $"   ·   {Lights.Name(soul.col)}빛" : "";
                newNames[n].text = $"{soul.name}   ·   {soul.symbol}{light}   ·   기본 {soul.@base}닢";
                newRules[n].text = soul.rule;
                n++;
            }
            newcomers[1].transform.parent.gameObject.SetActive(n > 1);
            ((RectTransform)newcomers[0].transform.parent).anchoredPosition = At(n > 1 ? 282 : 535, 249);
            briefingNote.text = day == 2 ? PairExample : $"직접 담기 {state.Capacity}명   ·   장착 {charms.Length} / {state.Slots}칸   ·   보유 {state.wallet}닢";
            if (state.longRun) ShowHearing(n);
            briefingAction.text = state.briefingPending ? "인양 시작" : "도감으로";
            briefing.SetActive(true);
        }

        private void ShowHearing(int newcomersToday)
        {
            int hearing = (day + 1) / 2;
            string stage = day % 2 == 0 ? $"제{hearing}심 · 오늘 납부하면 인장 획득" : $"제{hearing}심 전날";
            goalText.text = $"{stage}    /    오늘 할당 {state.Quota}닢    /    인양 {state.Remaining}회 남음";
            if (!state.HasLights) return;
            if (newcomersToday == 0)
            {
                headline.text = day == state.LastDay ? $"{day}일차   ·   마지막 심사" : $"{day}일차   ·   {Trial.Name(day)}";
                laterDay.SetActive(false);
                trialBrief.SetActive(true);
                trialTitle.text = "직접 담기   ·   " + Trial.Goal(day);
                trialExplanation.text = day switch
                {
                    8 => "오른쪽 글자 청·홍·금을 하나씩 담으세요. 순서는 자유입니다.",
                    9 => "달토끼 둘은 한 종류입니다. 이름이 다른 넋을 네 종류 모으세요.",
                    10 => "예를 들어 초승달인 달토끼(청)와 갓선비(홍)를 한 병에 담으세요.",
                    11 => "첫 세 자리를 A → B → A 순으로 담으세요. 홍·금·홍도 가능합니다.",
                    12 => "초승달·마름모·별과 청·홍·금이 한 병에 모두 있어야 합니다.",
                    13 => "같은 무늬 셋을 잇달아 담고, 병 안에 청빛이 둘 이상 있어야 합니다.",
                    _ => "청·홍·금을 다 담고 첫 넋과 마지막 넋의 왼쪽 무늬를 맞추세요."
                };
            }
            if (day == ShiftProgress.LightsDay)
            {
                dayTip.text = "왼쪽은 무늬, 오른쪽은 빛입니다. 초승달인 달토끼는 청빛, 갓선비는 홍빛입니다.\n청은 기다림, 홍은 그리움, 금은 미련입니다. 물품마다 보는 조건이 다릅니다.";
                return;
            }
            dayTip.text = $"{Trial.Name(day)}   ·   직접 {Trial.Goal(day)}   /   실패하면 그 병의 품삯만 {Trial.Loss(day)}% 감소\n장비와 연쇄로 따라온 넋은 시련에 세지 않습니다. 놓기 전에 강가 위쪽에서 결과를 확인하세요.";
            briefingNote.text = day == ShiftProgress.FirstOfferingDay ? $"{state.Rank} 승진 · 물품 {state.Slots}칸 개방   /   할당 초과 {ShiftProgress.ExemptSurplus}닢까지 보유, 그 위의 {ShiftProgress.OfferingPercent}%는 천도금입니다." :
                day == state.LastDay ? "오늘 납부하면 일곱 인장이 모두 모입니다. 강림이 저승문에서 기다립니다." :
                $"직접 담기 {state.Capacity}명   ·   물품 {charms.Length} / {state.Slots}칸   ·   보유 {state.wallet}닢   ·   인장 {(day - 1) / 2} / 7";
        }

        private GameObject trialBrief;
        private Text trialTitle, trialExplanation;

        private void CloseBriefing()
        {
            if (step == Step.Landing || inputFrame == Time.frameCount || !briefing.activeSelf) return;
            if (state.briefingPending)
            {
                var next = state.Copy();
                next.briefingPending = false;
                if (!SaveProgress(next)) return;
            }
            briefing.SetActive(false);
            inputFrame = Time.frameCount;
        }
    }
}
