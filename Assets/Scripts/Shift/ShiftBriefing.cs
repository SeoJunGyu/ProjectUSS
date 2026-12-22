using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Saves;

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
            var page = Frame(briefing.transform, "DayPage", 640, 360, 1070, 592).transform;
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
            dayTip = Label(page, "MarkMeaning", "무늬는 영혼을 나누는 표식입니다. 같은 무늬는 같은 색으로 빛납니다.\n다른 무늬끼리도 함께 담을 수 있습니다. 무늬와 순서에 따라 추가 품삯을 받습니다.",
                535, 403, 1000, 20, paper, 82);
            briefingNote = Label(page, "PairExample", PairExample, 535, 478, 1010, 18, Gold);
            briefingAction = ButtonAt(page, "StartHauling", "인양 시작", 535, 540, 280, CloseBriefing);
        }

        private void BuildMarkColumn(Transform page, int x, int sign, string caption)
        {
            var panel = Box(page, "SignGroup", x, 249, 482, 222,
                Pref.highContrast ? Color.black : new Color32(15, 41, 56, 255)).transform;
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
            secondDay.SetActive(day == 2);
            laterDay.SetActive(day > 2);
            headline.text = day == 2 ? "이튿날   ·   마름모 무늬의 영혼이 나타났습니다" :
                day == 3 ? "3일차   ·   별 무늬가 새로 나타났습니다" : $"{day}일차   ·   오늘 처음 만나는 영혼";
            goalText.text = $"{state.Rank} 차사    /    오늘 할당 {state.Quota}닢    /    인양 {state.Remaining}회 남음";
            dayTip.text = day == 2 ? "무늬는 영혼을 나누는 표식입니다. 같은 무늬는 같은 색으로 빛납니다.\n다른 무늬끼리도 함께 담을 수 있습니다. 무늬와 순서에 따라 추가 품삯을 받습니다." :
                day == 3 ? "초승달·마름모·별을 한 병에 담아 보세요. 삼색 댕기를 강화하면 주변 넋도 함께 옵니다.\n정식 차사로 승진해 다섯 번째 물품 칸이 열렸습니다." :
                day == 5 ? "선임 차사로 승진해 여섯 번째 물품 칸이 열렸습니다.\n장군령은 현재 호리병의 한도까지 직접 담으면 2닢을 더 줍니다." :
                day == 7 ? "마지막 근무입니다. 오늘 할당을 납부하면 수석 차사에 오릅니다.\n남은 명전은 오늘 할당에 쓸 수 없습니다." :
                "오늘부터 이 영혼도 강에 나타납니다. 다른 무늬와 섞어 담아도 됩니다.\n영혼 위에 마우스를 올려 수당 조건을 확인하세요.";
            int n = 0;
            foreach (var soul in data.spirits)
            {
                if (soul.firstDay != day) continue;
                newcomers[n].uvRect = Cell(soul.col, soul.row);
                patterns[n].texture = marks[soul.col % 3];
                patterns[n].color = Pref.highContrast ? Color.white : MarkTint(soul.col);
                newNames[n].text = $"{soul.name}   ·   {soul.symbol}   ·   기본 {soul.@base}닢";
                newRules[n].text = soul.rule;
                n++;
            }
            newcomers[1].transform.parent.gameObject.SetActive(n > 1);
            ((RectTransform)newcomers[0].transform.parent).anchoredPosition = At(n > 1 ? 282 : 535, 249);
            briefingNote.text = day == 2 ? PairExample : $"직접 담기 {state.Capacity}명   ·   장착 {charms.Length} / {state.Slots}칸   ·   보유 {state.wallet}닢";
            briefingAction.text = state.briefingPending ? "인양 시작" : "도감으로";
            briefing.SetActive(true);
        }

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
