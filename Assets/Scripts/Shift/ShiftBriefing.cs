using UnityEngine;
using UnityEngine.UI;
using AfterRiver.Saves;

namespace AfterRiver.Presentation
{
    public sealed partial class ShiftController
    {
        private GameObject briefing, reviewBriefing;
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
            Label(page, "NewDay", "이튿날   ·   마름모 무늬의 영혼이 나타났습니다", 535, 54, 1000, 29, Gold, 58);
            Label(page, "TodayGoal", $"오늘 할당  {data.quotas[1]}닢     /     인양 {ShiftProgress.DailyAttempts}회", 535, 104, 850, 21, paper);
            BuildMarkColumn(page, 282, 0, "첫날부터");
            BuildMarkColumn(page, 788, 1, "오늘 처음 등장");
            Label(page, "MarkMeaning", "무늬는 영혼을 나누는 표식입니다. 같은 무늬는 같은 색으로 빛납니다.\n다른 무늬끼리도 함께 담을 수 있습니다. 무늬와 순서에 따라 추가 품삯을 받습니다.",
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
            briefingNote.text = PairExample;
            briefingAction.text = state.briefingPending ? "인양 시작" : "도감으로";
            briefing.SetActive(true);
        }

        private void CloseBriefing()
        {
            if (inputFrame == Time.frameCount || !briefing.activeSelf) return;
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
